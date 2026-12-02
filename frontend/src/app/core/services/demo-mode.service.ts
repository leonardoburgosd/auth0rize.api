import { Injectable, inject, signal } from '@angular/core';
import { SetupService } from './setup.service';

@Injectable({ providedIn: 'root' })
export class DemoModeService {
  private readonly setupService = inject(SetupService);
  readonly isDemo = signal(false);

  load(): void {
    this.setupService.getStatus().subscribe({
      next: (res) => this.isDemo.set(!!res.data?.isDemo),
      error: () => this.isDemo.set(false)
    });
  }
}