import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { ReplaySubject, share, timer } from 'rxjs';
import { CV_URL } from './site';
import {
  ContactRequest,
  Experience,
  JobLink,
  Profile,
  ProjectDetail,
  ProjectSummary,
  Qualifications,
  QualityCheck,
  SkillCategory,
} from './models';

@Injectable({ providedIn: 'root' })
export class ContentService {
  private readonly http = inject(HttpClient);

  /** 網站標題與首頁會先後使用，5 秒內共用同一次結果。失敗時不保留。 */
  private readonly profile = this.http
    .get<Profile>('/api/profile')
    .pipe(share({ connector: () => new ReplaySubject(1), resetOnComplete: () => timer(5000) }));

  getProfile() {
    return this.profile;
  }

  getExperiences() {
    return this.http.get<Experience[]>('/api/experiences');
  }

  getSkills() {
    return this.http.get<SkillCategory[]>('/api/skills');
  }

  getQualifications() {
    return this.http.get<Qualifications>('/api/qualifications');
  }

  getProjects() {
    return this.http.get<ProjectSummary[]>('/api/projects');
  }

  getCv() {
    return this.http.get(CV_URL, { observe: 'response', responseType: 'blob' });
  }

  sendMessage(message: ContactRequest) {
    return this.http.post<void>('/api/contact', message);
  }

  getProject(slug: string) {
    return this.http.get<ProjectDetail>(`/api/projects/${encodeURIComponent(slug)}`);
  }

  getJobLink(slug: string) {
    return this.http.get<JobLink>(`/api/job-links/${encodeURIComponent(slug)}`);
  }

  getQualityChecks() {
    return this.http.get<QualityCheck[]>('/api/quality-checks');
  }
}
