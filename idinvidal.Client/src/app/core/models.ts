// 對應後端 idinvidal.Server/Dtos/PublicDtos.cs，日期格式為 yyyy-MM-dd

export type HighlightType = 'SuitableRole' | 'Value' | 'Strength';
export type SkillLevel = 'Basic' | 'Proficient' | 'Expert';

export interface ProjectLink {
  slug: string;
  title: string;
}

export interface Highlight {
  type: HighlightType;
  title: string;
  description: string;
  project: ProjectLink | null;
}

export interface Profile {
  fullName: string;
  headline: string;
  summary: string;
  story: string | null;
  keywords: string | null;
  location: string | null;
  gitHubUrl: string | null;
  linkedInUrl: string | null;
  highlights: Highlight[];
}

export interface Experience {
  id: number;
  companyName: string;
  jobTitle: string;
  startDate: string;
  endDate: string | null;
  summary: string;
  achievements: string[];
  projects: ProjectLink[];
}

export interface SkillEvidence {
  projectSlug: string;
  projectTitle: string;
  note: string | null;
}

export interface Skill {
  name: string;
  level: SkillLevel;
  startedYear: number | null;
  evidence: SkillEvidence[];
}

export interface SkillCategory {
  name: string;
  skills: Skill[];
}

export interface ProjectSummary {
  slug: string;
  title: string;
  role: string;
  summary: string;
  startDate: string;
  endDate: string | null;
  isFeatured: boolean;
  /** 第一張系統畫面。 */
  thumbnailUrl: string | null;
  skills: string[];
}

export interface ProjectDetail {
  slug: string;
  title: string;
  role: string;
  summary: string;
  problem: string;
  solution: string;
  result: string;
  reflection: string | null;
  startDate: string;
  endDate: string | null;
  repoUrl: string | null;
  demoUrl: string | null;
  videoUrl: string | null;
  skills: { name: string; note: string | null }[];
  improvements: Improvement[];
  documents: ProjectDocument[];
}

export interface Improvement {
  title: string;
  recordedDate: string;
  problem: string;
  cause: string;
  action: string;
  verification: string;
}

export interface ProjectDocument {
  title: string;
  description: string | null;
  kind: 'Requirement' | 'Diagram' | 'TestEvidence' | 'Other' | 'Screenshot';
  url: string;
  isImage: boolean;
  sizeBytes: number;
}

export interface ContactRequest {
  name: string;
  email: string;
  message: string;
  /** 誘捕自動程式的欄位，一般訪客不會填寫。 */
  website: string;
}

export interface Education {
  school: string;
  major: string;
  degree: string | null;
  startDate: string;
  endDate: string | null;
}

export interface Certification {
  name: string;
  issuer: string;
  issuedDate: string;
  expiryDate: string | null;
  credentialUrl: string | null;
}

export interface JobLink {
  headline: string | null;
  featuredProjectSlugs: string[];
}

export interface Qualifications {
  educations: Education[];
  certifications: Certification[];
  languages: { name: string; level: string }[];
}

export type QualityCheckCategory = 'UnitTest' | 'IntegrationTest' | 'Sast' | 'Sca' | 'SecretsScan' | 'Dast' | 'HostScan';
export type QualityCheckStatus = 'Pass' | 'Warn' | 'Fail';

/** 某一類品質／安全檢查最近一次的結果。 */
export interface QualityCheck {
  category: QualityCheckCategory;
  status: QualityCheckStatus;
  summary: string;
  detailUrl: string | null;
  ranOn: string;
}
