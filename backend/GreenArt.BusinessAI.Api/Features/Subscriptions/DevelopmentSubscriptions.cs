using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

public static class DevelopmentSubscriptions
{
    private sealed record Terms(string Code,string PackageKey,int Version,string Name,string? Description,
        long? PriceMinorUnits,string Currency,int MaxTeamMembers,List<Benefit> Features);

    public static bool Allowed(IHostEnvironment env,IConfiguration config,string? credential)
    {
        if(!env.IsDevelopment() || !config.GetValue<bool>("SubscriptionAdmin:Enabled")
           || credential is not {Length:>=32} || config["SubscriptionAdmin:Digest"] is not {Length:64} digest)return false;
        var actual=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(credential)));
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(actual),Encoding.ASCII.GetBytes(digest));
    }

    public static async Task Run(string[] args,IServiceProvider services)
    {
        var config=services.GetRequiredService<IConfiguration>();
        var env=services.GetRequiredService<IHostEnvironment>();
        if(!Allowed(env,config,Environment.GetEnvironmentVariable("GREENART_SUBSCRIPTION_ADMIN")))
            throw new UnauthorizedAccessException();
        var db=services.GetRequiredService<BusinessDbContext>();
        var target=new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        if(target.Host!="127.0.0.1" || target.Port!=55433 ||
           target.Database is not ("greenart_business_ai" or "greenart_business_ai_tests"))
            throw new UnauthorizedAccessException();
        var clock=services.GetRequiredService<TimeProvider>();
        var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){
            UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
            Converters={new JsonStringEnumConverter(allowIntegerValues:false)}};
        if(args is ["plan-create",var file])
        {
            var t=JsonSerializer.Deserialize<Terms>(await File.ReadAllTextAsync(file),json)!;
            if(t.PriceMinorUnits is null || t.Features==null || t.Features.Any(f=>!Enum.IsDefined(f.FeatureKey)))
                throw new ArgumentException();
            var plan=new Plan {Code=t.Code.Trim(),PackageKey=t.PackageKey.Trim(),Version=t.Version,Name=t.Name.Trim(),
                Description=t.Description,PriceMinorUnits=t.PriceMinorUnits.Value,Currency=t.Currency,MaxTeamMembers=t.MaxTeamMembers,Features=t.Features};
            db.SubscriptionPlans.Add(plan);
            await db.SaveChangesAsync();
            Console.WriteLine($"Draft {plan.Id}");
            return;
        }
        if(args is ["plan-publish" or "plan-retire",var id])
        {
            var p=await db.SubscriptionPlans.SingleAsync(p=>p.Id==Guid.Parse(id));
            var publish=args[0]=="plan-publish";
            if(publish!=(p.PublishedAt==null) || (!publish&&!p.IsActive))throw new InvalidOperationException();
            p.IsActive=publish;
            p.UpdatedAt=clock.GetUtcNow().UtcDateTime;
            if(publish)p.PublishedAt=p.UpdatedAt;
            await db.SaveChangesAsync();
            return;
        }
        if(args is ["inspect",var orgId])
        {
            var history=await services.GetRequiredService<Entitlements>().History(Guid.Parse(orgId)).ToListAsync();
            foreach(var row in history)Console.WriteLine($"{row.Id} {row.Effective(clock.GetUtcNow().UtcDateTime)} {row.StartsAt:O} {row.ExpiresAt:O}");
            return;
        }
        if(args.Length!=3)throw new ArgumentException();
        var org=Guid.Parse(args[1]);
        var reference=Guid.Parse(args[2]);
        await using var tx=await db.Database.BeginTransactionAsync();
        if(!(await db.LockOrganization(org,default)).IsActive)throw new InvalidOperationException();
        var now=clock.GetUtcNow().UtcDateTime;
        Subscription s;
        if(args[0] is "grant" or "pending" or "renew")
        {
            var plan=await db.SubscriptionPlans.FromSqlInterpolated(
                $"SELECT * FROM \"SubscriptionPlans\" WHERE \"Id\" = {reference} FOR UPDATE").SingleAsync();
            if(!plan.IsActive || plan.PublishedAt==null)throw new InvalidOperationException();
            s=new Subscription { OrganizationId=org,Plan=plan,GrantSource="Development",CreatedAt=now,UpdatedAt=now };
            if(args[0]!="pending"){
                var last=await db.Subscriptions.Where(x=>x.OrganizationId==org && (x.Status==State.Active||x.Status==State.Suspended))
                    .MaxAsync(x=>x.ExpiresAt);
                Lifecycle.Transition(s,"activate",now,args[0]=="renew"&&last>now?last:null);
            }
            db.Subscriptions.Add(s);
        }
        else
        {
            s=await db.Subscriptions.Include(x=>x.Plan).SingleAsync(x=>x.Id==reference&&x.OrganizationId==org&&x.GrantSource=="Development");
            Lifecycle.Transition(s,args[0],now);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Console.WriteLine($"Development grant {s.Id} {s.Effective(now)}");
    }
}
