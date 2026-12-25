import {
  House,
  Users,
  Sparkles,
  Workflow,
  ChartColumn,
  Contact,
  ScanLine,
  Megaphone,
  Crown,
  Settings,
} from "lucide-react-native";
export const pages = {
  home: [House, "Home", "Business overview"],
  leads: [Users, "Leads", "Review new enquiries and their progress."],
  assistant: [
    Sparkles,
    "AI Assistant",
    "Explore example questions for your business.",
  ],
  automation: [Workflow, "Automation", "Review sample workflows and activity."],
  reports: [ChartColumn, "Reports", "Explore business performance."],
  crm: [Contact, "CRM", "Manage customer relationships."],
  ocr: [ScanLine, "Document OCR", "Extract property details."],
  "meta-ads": [Megaphone, "Meta Ads", "Monitor campaign spend."],
  subscription: [Crown, "Subscription", "Review workspace access."],
  settings: [Settings, "Settings", "Manage your preferences."],
} as const;
export type Page = keyof typeof pages;
export const all = Object.keys(pages) as Page[];
export const primary = all.slice(0, 5);
export function path(page: Page) {
  return page === "home"
    ? ("/business" as const)
    : (`/business/${page}` as const);
}
