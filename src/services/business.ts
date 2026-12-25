import type { Overview } from "../types";
export interface BusinessService {
  getOverview(): Promise<Overview>;
}
