export interface CompanyBrand {
  logo: string | null;
  fit: "contain" | "cover";
}

function normalize(name: string): string {
  return name
    .toLowerCase()
    .replace(/[^a-z0-9\s]/g, " ")
    .replace(/\s+/g, " ")
    .trim();
}

const BRANDS: { match: string[]; logo: string | null; fit: CompanyBrand["fit"] }[] = [
  {
    match: ["rimba razia", "rimba", "terengganu petting zoo"],
    logo: "/logos/rimba-razia.png",
    fit: "cover",
  },
  {
    match: ["razia village"],
    logo: "/logos/razia-village.png",
    fit: "contain",
  },
  {
    match: ["committed firearms", "commited firearms", "firearms"],
    logo: "/logos/committed-firearms.png",
    fit: "contain",
  },
  {
    match: ["sweet pinky beauty house", "sweet pinky", "pinky"],
    logo: "/logos/sweet-pinky.png",
    fit: "contain",
  },
  {
    match: ["skytrack billboard", "skytrack"],
    logo: null,
    fit: "contain",
  },
];

export function getCompanyBrand(companyName: string): CompanyBrand {
  const n = ` ${normalize(companyName)} `;
  for (const b of BRANDS) {
    if (b.match.some((k) => n.includes(` ${k} `) || n.includes(k))) {
      return { logo: b.logo, fit: b.fit };
    }
  }
  return { logo: null, fit: "contain" };
}

export function companyInitials(companyName: string): string {
  const words = companyName.trim().split(/\s+/).filter(Boolean);
  if (words.length === 0) return "?";
  if (words.length === 1) return words[0].slice(0, 2).toUpperCase();
  return (words[0][0] + words[1][0]).toUpperCase();
}
