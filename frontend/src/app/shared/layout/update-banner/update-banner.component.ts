import { Component, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faChevronDown,
  faDownload,
  faRotate,
  faTriangleExclamation,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';
import { SystemUpdateService } from '../../../core/services/update.service';

/**
 * Aviso de nueva versión en el panel: muestra la versión publicada en GitHub,
 * descarga los cambios completos y ofrece el botón para iniciar la actualización.
 */
@Component({
  selector: 'app-update-banner',
  standalone: true,
  imports: [FontAwesomeModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './update-banner.component.html',
})
export class UpdateBannerComponent {
  readonly updates = inject(SystemUpdateService);

  readonly showChanges = signal(false);
  readonly copied = signal(false);

  readonly faDownload = faDownload;
  readonly faRotate = faRotate;
  readonly faXmark = faXmark;
  readonly faChevronDown = faChevronDown;
  readonly faTriangleExclamation = faTriangleExclamation;

  /** Resumen de la actualización: commits, archivos y autor. */
  readonly summary = computed(() => {
    const status = this.updates.status();
    if (!status) return '';

    const parts: string[] = [];
    if (status.pendingCommits > 0) {
      parts.push(`${status.pendingCommits} commit${status.pendingCommits === 1 ? '' : 's'}`);
    }
    if (status.pendingFiles > 0) {
      parts.push(`${status.pendingFiles} archivo${status.pendingFiles === 1 ? '' : 's'}`);
    }
    if (status.latestCommit?.authorName) {
      parts.push(status.latestCommit.authorName);
    }
    return parts.join(' · ');
  });

  /** Estado de la descarga: tamaño y número de archivos preparados. */
  readonly stagedLabel = computed(() => {
    const status = this.updates.status();
    if (!status || status.stage !== 'Ready') return '';
    const size = this.fileSize(status.stagedSizeBytes);
    const files = status.stagedFileCount;
    return `Descargada en el servidor${size ? ` (${size}` : ''}${size ? `, ${files} archivos)` : ''}. Lista para aplicar.`;
  });

  toggleChanges(): void {
    this.showChanges.update((value) => !value);
  }

  changeLabel(changeType: string): string {
    switch ((changeType || '').toLowerCase()) {
      case 'added':
        return 'nuevo';
      case 'removed':
        return 'eliminado';
      case 'renamed':
        return 'renombrado';
      default:
        return 'modificado';
    }
  }

  fileSize(bytes: number | null | undefined): string {
    if (!bytes || bytes <= 0) return '';
    if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  copyInstructions(): void {
    const text = this.updates.instructions();
    const clipboard = navigator.clipboard;
    if (!text || !clipboard) return;

    clipboard
      .writeText(text)
      .then(() => {
        this.copied.set(true);
        setTimeout(() => this.copied.set(false), 2500);
      })
      .catch(() => {
        // Sin permiso de portapapeles: el texto queda visible para copiarlo a mano.
      });
  }
}
