import type { BusinessService } from "../services/business";
export const demoService: BusinessService = {
  async getOverview() {
    return {
      customers: 248,
      followUps: 8,
      newLeads: 12,
      customer: { id: "c1", name: "Kavya Raman" },
      examples: [
        { id: "1", name: "Ananya Rao", source: "Meta Ads", stage: "New" },
        { id: "2", name: "Rahul Nair", source: "Website", stage: "Contacted" },
      ],
      campaign: { name: "Chennai · Luxury apartments", spend: 1240, leads: 10 },
      activity: [
        { name: "Assigned Ananya Rao to the sales team", time: "9:42 AM" },
        { name: "Scheduled a follow-up with Rahul Nair", time: "9:15 AM" },
        { name: "Prepared the daily lead report", time: "8:00 AM" },
      ],
    };
  },
};
