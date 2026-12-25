import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CV_URL } from './site';
import { ContactRequest, Experience, Profile, ProjectDetail, ProjectSummary, Qualifications, SkillCategory } from './models';

@Injectable({ providedIn: 'root' })
export class ContentService {
  private readonly http = inject(HttpClient);

  getProfile() {
    return this.http.get<Profile>('/api/profile');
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
}
