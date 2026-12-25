export const c = {
  primary: "#7037DF",
  dark: "#471698",
  secondary: "#EEE7FF",
  bg: "#F7F7FC",
  surface: "#FFFFFF",
  ink: "#201B33",
  muted: "#655F76",
  line: "#E7E4EF",
  success: "#107150",
  warning: "#945400",
  error: "#BB2844",
  info: "#285DB2",
};
export const g = { xs: 4, sm: 8, md: 12, lg: 16, xl: 24, xxl: 32 };
export const r = { small: 10, card: 18, pill: 99 };
export const shadow = {
  shadowColor: c.ink,
  shadowOpacity: 0.045,
  shadowRadius: 10,
  shadowOffset: { width: 0, height: 3 },
  elevation: 1,
};
export const type = {
  small: { fontSize: 13, lineHeight: 19 },
  body: { fontSize: 15, lineHeight: 22 },
  heading: { fontSize: 19, lineHeight: 26, fontWeight: "700" },
  title: {
    fontSize: 28,
    lineHeight: 35,
    fontWeight: "700",
    letterSpacing: -0.8,
  },
} as const;
