export interface Customer {
  id: string;
  name: string;
}
export interface Lead extends Customer {
  source: string;
  stage: string;
}
export interface Document {
  id: string;
  filename: string;
}
export interface Campaign {
  name: string;
  spend: number;
  leads: number;
}
export interface Automation {
  name: string;
  time: string;
}
export type Subscription = import("@/services/subscriptions").Status;
export interface Organization {
  id: string;
  name: string;
}
export interface BusinessUser {
  id: string;
  name: string;
}
export interface Overview {
  customers: number;
  followUps: number;
  newLeads: number;
  leads: Lead[];
  campaign: Campaign;
  activity: Automation[];
  customer: Customer;
}
