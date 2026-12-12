import {
  Component,
  inject,
  signal,
  computed,
  Input,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faRightLeft,
  faPaperPlane,
  faCircleCheck,
  faHourglassHalf,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';
import { AuthService } from '../../core/services/auth.service';
import { AdminTransferService } from '../../core/services/admin-transfer.service';
import { UserService, User } from '../../core/services/user.service';

interface AdminTransfer {
  id: string;
  fromUserId: number;
  toUserId: number;
  status: string;
  requestedDate: string;
  fromUserConfirmedDate: string | null;
  toUserConfirmedDate: string | null;
  completedDate: string | null;
  expirationDate: string;
  reason: string | null;
}

@Component({
  selector: 'app-admin-transfer',
  standalone: true,
  imports: [DatePipe, FontAwesomeModule],
  templateUrl: './admin-transfer.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './admin-transfer.component.scss',
})
export class AdminTransferComponent implements OnInit {
  private transferService = inject(AdminTransferService);
  private userService = inject(UserService);
  private authService = inject(AuthService);

  @Input() embedded = false;
  @Input() canInitiate = true;

  readonly faRightLeft = faRightLeft;
  readonly faPaperPlane = faPaperPlane;
  readonly faCircleCheck = faCircleCheck;
  readonly faHourglassHalf = faHourglassHalf;
  readonly faXmark = faXmark;

  user = computed(() => this.authService.currentUser());
  pendingTransfers = signal<AdminTransfer[]>([]);
  users = signal<User[]>([]);
  selectedUserId = signal<number | null>(null);
  loading = signal(false);
  message = signal('');
  error = signal('');

  ngOnInit(): void {
    this.loadPending();
    if (this.canInitiate) {
      this.loadUsers();
    }
  }

  onTargetChange(value: string): void {
    const id = Number(value);
    this.selectedUserId.set(id > 0 ? id : null);
  }

  loadPending(): void {
    this.transferService.getPending().subscribe({
      next: (res) => {
        if (res.success) this.pendingTransfers.set(res.data || []);
      },
    });
  }

  loadUsers(): void {
    this.userService.getPaged(1, 100).subscribe({
      next: (res) => {
        const data: any = res.data || {};
        const items: User[] = data.users ?? data.items ?? [];
        const currentId = this.user()?.userId;
        this.users.set(items.filter((u) => u.id !== currentId && u.isActive));
      },
    });
  }

  requestTransfer(): void {
    const fromUserId = this.user()?.userId;
    const toUserId = this.selectedUserId();
    if (!fromUserId || !toUserId) return;

    this.loading.set(true);
    this.message.set('');
    this.error.set('');
    this.transferService.requestTransfer(fromUserId, toUserId).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.success) {
          this.message.set('Transferencia solicitada. Confírmala para continuar con el proceso.');
          this.selectedUserId.set(null);
          this.loadPending();
        } else {
          this.error.set(res.message || 'No se pudo solicitar la transferencia.');
        }
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.apiError(err, 'No se pudo solicitar la transferencia.'));
      },
    });
  }

  confirmOwner(transfer: AdminTransfer): void {
    this.runAction(
      this.transferService.confirmOwner(transfer.id),
      'Transferencia confirmada por el propietario.',
    );
  }

  confirmTarget(transfer: AdminTransfer): void {
    this.runAction(
      this.transferService.accept(transfer.id),
      'Transferencia confirmada por el usuario destino.',
    );
  }

  complete(transfer: AdminTransfer): void {
    this.runAction(
      this.transferService.complete(transfer.id),
      'Transferencia completada. El ownership fue transferido.',
    );
  }

  cancel(transfer: AdminTransfer): void {
    if (!confirm('¿Cancelar esta transferencia?')) return;
    this.runAction(this.transferService.cancel(transfer.id), 'Transferencia cancelada.');
  }

  canConfirmOwner(transfer: AdminTransfer): boolean {
    return transfer.status === 'PENDING' && this.user()?.userId === transfer.fromUserId;
  }

  canConfirmTarget(transfer: AdminTransfer): boolean {
    return transfer.status === 'CONFIRMED_BY_OWNER' && this.user()?.userId === transfer.toUserId;
  }

  canComplete(transfer: AdminTransfer): boolean {
    return transfer.status === 'CONFIRMED_BY_TARGET' && this.user()?.userId === transfer.fromUserId;
  }

  canCancel(transfer: AdminTransfer): boolean {
    const userId = this.user()?.userId;
    const active = ['PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET'].includes(
      transfer.status,
    );
    return active && (userId === transfer.fromUserId || userId === transfer.toUserId);
  }

  statusLabel(status: string): string {
    switch (status) {
      case 'PENDING':
        return 'Pendiente del propietario';
      case 'CONFIRMED_BY_OWNER':
        return 'Confirmada por el propietario';
      case 'CONFIRMED_BY_TARGET':
        return 'Confirmada por el destino';
      case 'COMPLETED':
        return 'Completada';
      case 'CANCELLED':
        return 'Cancelada';
      case 'EXPIRED':
        return 'Expirada';
      default:
        return status;
    }
  }

  statusClass(status: string): string {
    switch (status) {
      case 'COMPLETED':
        return 'bg-emerald-100 text-emerald-800';
      case 'CANCELLED':
      case 'EXPIRED':
        return 'bg-red-100 text-red-800';
      default:
        return 'bg-amber-100 text-amber-800';
    }
  }

  shortId(id: string): string {
    return id ? id.substring(0, 8) : '';
  }

  private runAction(
    request: ReturnType<AdminTransferService['accept']>,
    successMessage: string,
  ): void {
    this.loading.set(true);
    this.message.set('');
    this.error.set('');
    request.subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.success) {
          this.message.set(successMessage);
          this.loadPending();
        } else {
          this.error.set(res.message || 'No se pudo completar la operación.');
        }
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.apiError(err, 'No se pudo completar la operación.'));
      },
    });
  }

  private apiError(err: any, fallback: string): string {
    const errors = err?.error?.errors;
    if (errors && typeof errors === 'object') {
      const msgs = Object.values(errors).flat() as string[];
      if (msgs.length) return msgs.join(' ');
    }
    return err?.error?.message || fallback;
  }
}
