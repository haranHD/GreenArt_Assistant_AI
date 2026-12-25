import { usePreferences } from "../store/preferences";
import { pages, type Page } from "../config/pages";
const tamil: Partial<Record<Page, string>> = {
  home: "முகப்பு",
  leads: "வாய்ப்புகள்",
  assistant: "AI உதவியாளர்",
  automation: "தானியக்கம்",
  reports: "அறிக்கைகள்",
  settings: "அமைப்புகள்",
  subscription: "சந்தா",
};
export function useLabel() {
  const language = usePreferences((s) => s.language);
  return (p: Page) =>
    language === "ta" ? (tamil[p] ?? pages[p][1]) : pages[p][1];
}
