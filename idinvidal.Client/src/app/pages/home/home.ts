import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { Highlight, HighlightType } from '../../core/models';
import { LoadMessage } from '../../shared/load-message';

@Component({
  selector: 'app-home',
  imports: [LoadMessage, RouterLink],
  templateUrl: './home.html',
})
export class Home {
  private readonly content = inject(ContentService);
  protected readonly state = loadInBrowser(() => this.content.getProfile());

  protected readonly sections: { type: HighlightType; title: string }[] = [
    { type: 'SuitableRole', title: '適合的職位' },
    { type: 'Value', title: '能帶來的價值' },
    { type: 'Strength', title: '優點' },
  ];

  protected ofType(highlights: Highlight[], type: HighlightType): Highlight[] {
    return highlights.filter((h) => h.type === type);
  }
}
