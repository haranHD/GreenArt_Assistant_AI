using GreenArt.BusinessAI.Api.Features.Subscriptions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

using GreenArt.BusinessAI.Api.Features.Crm;
public partial class IdentityTests
{
    [Theory]
    [InlineData("98765 43210", "+919876543210")]
    [InlineData("0091 9876543210", "+919876543210")]
    [InlineData("+44 7700 900123", "+447700900123")]
    public void Normalize(string raw, string expected) => Assert.Equal(expected, CrmService.Phone(raw));
    [Fact]
    public async Task CrmWorkflow()
    {
        var cs = Environment.GetEnvironmentVariable("GREENART_TEST_DB");
        var target = new NpgsqlConnectionStringBuilder(cs);
        Assert.Equal("greenart_business_ai_tests", target.Database);
        Assert.Equal("greenart_test", target.Username);
        Assert.Equal("127.0.0.1", target.Host);
        Assert.Equal(55433, target.Port);
        var clock = new Clock();
        using var server = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("ConnectionStrings:Business", cs)
             .ConfigureServices(s => s.AddSingleton<TimeProvider>(clock)));
        server.UseKestrel();
        using var a = server.CreateClient();
        using var b = server.CreateClient();
        using var c = server.CreateClient();
        using var scope = server.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessDbContext>();
        Assert.Equal(target.Database, db.Database.GetDbConnection().Database);
        var files = new List<string>();
        async Task<Guid> SignIn(HttpClient client)
        {
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var user = new BusinessUser { DisplayName = "Test", ExternalIdentityProvider = "local-development", ExternalUserId = Guid.NewGuid().ToString() };
            db.BusinessUsers.Add(user);
            await db.SaveChangesAsync();
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GreenArtBusinessAI", "identities", target.Database!);
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))));
            files.Add(file);
            await File.WriteAllTextAsync(file, user.ExternalUserId);
            var login = await client.PostAsJsonAsync(Login, new Credential(key));
            login.EnsureSuccessStatusCode();
            client.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<Session>())!.Token);
            var profile = await client.GetFromJsonAsync<JsonElement>(Root + "me");
            Assert.Equal(user.Id, profile.GetProperty("user").GetProperty("id").GetGuid());
            return user.Id;
        }
        async Task<string> Create(HttpClient client)
        {
            var response = await client.PostAsJsonAsync(Orgs, new
            {
                name = "Team",
                businessType = "IndividualAgent"
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var item = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Owner", item.GetProperty("role").GetString());
            return Orgs + "/" + item.GetProperty("id").GetGuid();
        }

        try
        {
            var owner = await SignIn(a);
            var manager = await SignIn(b);
            var sales = await SignIn(c);
            var one = await Create(a);
            var two = await Create(b);
            var root = one + "/crm";
            var url = root + "/customers";
            var org = Guid.Parse(one.Split('/').Last());
            async Task<JsonElement> Call(HttpClient who, string method, string path, object? body = null, int expected = 200)
            {
                using var req = new HttpRequestMessage(new HttpMethod(method), path);
                if (body != null)
                    req.Content = JsonContent.Create(body);
                using var response = await who.SendAsync(req);
                var text = await response.Content.ReadAsStringAsync();
                Assert.True(expected == (int)response.StatusCode, $"{path}: {response.StatusCode} {text}");
                return expected == 204 ? default : JsonSerializer.Deserialize<JsonElement>(text);
            }
            await Call(a, "GET", url, null, 403);
            await SubscriptionTests.Grant(db, org, 3, clock.Now.UtcDateTime, crmLimit: 2);
            await Call(a, "GET", two + "/crm/dashboard", null, 403);
            await SubscriptionTests.Grant(db, Guid.Parse(two.Split('/').Last()), 3, clock.Now.UtcDateTime, includeCrm: false);
            var missing = await Call(b, "GET", two + "/crm/dashboard", null, 403);
            Assert.Equal("FEATURE_NOT_INCLUDED", missing.GetProperty("code").GetString());
            await Call(a, "POST", one + "/members", new
            {
                userId = manager,
                role = "Manager"
            }, 204);
            await Call(a, "POST", one + "/members", new
            {
                userId = sales,
                role = "SalesRepresentative"
            }, 204);
            var sid = await db.OrganizationMembers.Where(m => m.OrganizationId == org && m.UserId == sales).Select(x => x.Id).SingleAsync();
            var other = await db.OrganizationMembers.Where(m => m.OrganizationId != org && m.UserId == manager).Select(x => x.Id).FirstAsync();
            var contact = new Contact("Fixture", "9876543210", null, null, null, null, null, "New");
            var r = new RequirementInput("ResidentialLand", "Buy", "Chennai", 1, 200, 1, 2, "Cent", null);
            var d = new Creation(Guid.NewGuid(), contact, null, [r]);
            await Call(a, "POST", url, d with
            {
                Customer = contact with
                {
                    PhoneNumber = "abc"
                }
            }, 400);
            await Call(a, "POST", url, d with
            {
                AssignedMemberId = other
            }, 400);
            await Call(a, "POST", url, d with
            {
                Requirements = [r with { MinimumBudget = 201 }]
            }, 400);
            await Call(a, "POST", url, d with
            {
                Requirements = [r with { MinimumArea = 3 }]
            }, 400);
            var row = await Call(a, "POST", url, d);
            var id = row.GetProperty("id").GetGuid();
            var path = url + "/" + id;
            Assert.Equal(id, (await Call(a, "POST", url, d)).GetProperty("id").GetGuid());
            await Call(c, "GET", path, null, 404);
            await Call(b, "POST", url, d with
            {
                OperationId = Guid.NewGuid()
            }, 409);
            Assert.True((await Call(a, "POST", url + "/check-duplicates", new
            {
                phoneNumber = "+919876543210"
            })).GetProperty("duplicate").GetBoolean());
            Guid Ver(JsonElement x) => x.GetProperty("version").GetGuid();
            await Call(b, "POST", path + "/archive", new
            {
                version = Ver(row)
            }, 403);
            row = await Call(b, "PATCH", path + "/assignment", new
            {
                version = Ver(row),
                assignedMemberId = sid
            });
            await Call(c, "PATCH", path + "/assignment", new
            {
                version = Ver(row)
            }, 403);
            var edit = contact with
            {
                Status = "Interested",
                Version = Ver(row)
            };
            row = await Call(c, "PATCH", path, edit);
            await Call(c, "PATCH", path, edit, 409);
            await Call(c, "POST", path + "/activities/notes", new
            {
                text = "Interaction"
            });
            var reqs = path + "/requirements";
            var req = (await Call(c, "GET", reqs)).GetProperty("items")[0];
            var link = reqs + "/" + req.GetProperty("id").GetGuid();
            req = await Call(c, "PATCH", link, r with
            {
                Version = Ver(req),
                MaximumArea = 3
            });
            Assert.Equal(1, (await Call(c, "GET", url + "?search=fixture&propertyType=ResidentialLand&status=Interested&pageSize=1")).GetProperty("total").GetInt32());
            await Call(c, "DELETE", link, new
            {
                version = Ver(req)
            });
            var task = await Call(c, "POST", path + "/follow-ups", new
            {
                assignedMemberId = sid,
                followUpType = "Meeting",
                title = "Visit",
                scheduledAt = clock.Now.AddMinutes(1)
            });
            var schedule = path + "/follow-ups/" + task.GetProperty("id").GetGuid();
            task = await Call(b, "PATCH", schedule, new
            {
                version = Ver(task),
                assignedMemberId = sid,
                followUpType = "SiteVisit",
                title = "Revised",
                scheduledAt = clock.Now.AddMinutes(2)
            });
            Assert.Equal(1, (await Call(c, "GET", root + "/follow-ups?view=upcoming")).GetProperty("total").GetInt32());
            clock.Now = clock.Now.AddMinutes(3);
            Assert.True((await Call(c, "GET", root + "/follow-ups?view=overdue")).GetProperty("items")[0].GetProperty("overdue").GetBoolean());
            Assert.Equal(1, (await Call(c, "GET", root + "/dashboard")).GetProperty("overdue").GetInt32());
            await Call(c, "POST", path + "/follow-ups/" + task.GetProperty("id").GetGuid() + "/complete", new
            {
                version = Ver(task)
            });
            Assert.Equal(0, (await Call(c, "GET", root + "/dashboard")).GetProperty("overdue").GetInt32());
            Assert.True((await Call(b, "GET", path + "/activities")).GetProperty("total").GetInt32() >= 8);
            var pending = await Call(c, "POST", path + "/follow-ups", new
            {
                assignedMemberId = sid,
                followUpType = "Meeting",
                title = "Next",
                scheduledAt = clock.Now.AddMinutes(5)
            });
            await Call(a, "POST", path + "/archive", new
            {
                version = Ver(row)
            }, 409);
            row = await Call(a, "POST", path + "/archive", new
            {
                version = Ver(row),
                confirm = true
            });
            Assert.Equal("Cancelled", (await db.CustomerFollowUps.FindAsync(pending.GetProperty("id").GetGuid()))!.Status);
            await Call(c, "GET", path, null, 404);
            await Call(a, "POST", path + "/restore", new
            {
                version = Ver(row)
            });
            var race = await Task.WhenAll(Enumerable.Range(0, 2).Select(i => c.PostAsJsonAsync(url, d with { OperationId = Guid.NewGuid(), Customer = contact with { ConfirmDuplicate = true } })));
            Assert.Single(race, x => x.IsSuccessStatusCode);
            Assert.Single(race, x => x.StatusCode == HttpStatusCode.Forbidden);
            Assert.Equal(2, await db.FeatureUsageEvents.CountAsync(x => x.OrganizationId == org));
            Assert.Equal(2, (await Call(c, "GET", url + "?page=2&pageSize=1")).GetProperty("total").GetInt32());
            var grant = await db.Subscriptions.SingleAsync(x => x.OrganizationId == org);
            Lifecycle.Transition(grant, "expire", clock.Now.UtcDateTime);
            await db.SaveChangesAsync();
            await Call(a, "GET", path);
            await Call(a, "POST", path + "/activities/notes", new
            {
                text = "read only"
            }, 403);
        }
        finally { foreach (var file in files) File.Delete(file); }
    }
}
