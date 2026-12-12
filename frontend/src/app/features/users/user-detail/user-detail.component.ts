import { Component, inject, signal, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import {
  faArrowLeft,
  faGlobe,
  faBuilding,
  faMobileScreen,
  faPlus,
  faXmark,
  faCircleCheck,
  faBan,
} from '@fortawesome/free-solid-svg-icons';
import { UserService, User } from '../../../core/services/user.service';
import { DomainService, Domain } from '../../../core/services/domain.service';
import { CompanyService, Company } from '../../../core/services/company.service';
import { ApplicationService, App } from '../../../core/services/application.service';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-user-detail',
  standalone: true,
  imports: [RouterLink, FontAwesomeModule],
  templateUrl: './user-detail.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './user-detail.component.scss',
})
export class UserDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private userService = inject(UserService);
  private domainService = inject(DomainService);
  private companyService = inject(CompanyService);
  private appService = inject(ApplicationService);
  private authService = inject(AuthService);

  readonly faArrowLeft = faArrowLeft;
  readonly faGlobe = faGlobe;
  readonly faBuilding = faBuilding;
  readonly faMobileScreen = faMobileScreen;
  readonly faPlus = faPlus;
  readonly faXmark = faXmark;
  readonly faCircleCheck = faCircleCheck;
  readonly faBan = faBan;

  user = signal<User | null>(null);
  activeTab = signal<'domains' | 'companies' | 'applications'>('domains');
  assignedDomains = signal<any[]>([]);
  assignedCompanies = signal<any[]>([]);
  assignedApplications = signal<any[]>([]);
  allDomains = signal<Domain[]>([]);
  allCompanies = signal<Company[]>([]);
  allApplications = signal<App[]>([]);
  showAssign = signal(false);
  assignAsAdmin = signal(false);
  readonly isSuperAdmin = this.authService.isSuperAdmin();

  private userId = 0;

  ngOnInit(): void {
    this.userId = +this.route.snapshot.paramMap.get('id')!;
    this.loadUser();
    this.loadAssignments();
    this.loadAllEntities();
  }

  loadUser(): void {
    this.userService.getById(this.userId).subscribe({
      next: (res) => {
        if (res.success) this.user.set(res.data);
      },
    });
  }

  loadAssignments(): void {
    this.assignedDomains.set([]);
    this.assignedCompanies.set([]);
    this.userService.getApplications(this.userId).subscribe({
      next: (res) => {
        if (res.success) this.assignedApplications.set(res.data || []);
      },
      error: () => this.assignedApplications.set([]),
    });
  }

  loadAllEntities(): void {
    this.domainService.getAll().subscribe({
      next: (res) => {
        if (res.success) this.allDomains.set(res.data || []);
      },
    });
    this.companyService.getPaged(1, 100).subscribe({
      next: (res) => {
        if (res.success) this.allCompanies.set(res.data?.items || []);
      },
    });
    this.appService.getAll().subscribe({
      next: (res) => {
        if (res.success) this.allApplications.set(res.data || []);
      },
    });
  }

  setTab(tab: 'domains' | 'companies' | 'applications'): void {
    this.activeTab.set(tab);
    this.showAssign.set(false);
  }

  assignDomain(domainId: string): void {
    this.userService.assignDomain({ userId: this.userId, domainId: +domainId }).subscribe({
      next: () => {
        this.loadAssignments();
        this.showAssign.set(false);
      },
    });
  }

  removeDomain(domainId: number): void {
    this.userService.removeDomain(this.userId, domainId).subscribe({
      next: () => this.loadAssignments(),
    });
  }

  assignCompany(companyId: string): void {
    this.userService.assignCompany({ userId: this.userId, companyId: +companyId }).subscribe({
      next: () => {
        this.loadAssignments();
        this.showAssign.set(false);
      },
    });
  }

  removeCompany(companyId: number): void {
    this.userService.removeCompany(this.userId, companyId).subscribe({
      next: () => this.loadAssignments(),
    });
  }

  assignApplication(applicationId: string, asAdmin = false): void {
    this.userService
      .assignApplication({
        userId: this.userId,
        applicationId: +applicationId,
        isApplicationAdmin: asAdmin,
      })
      .subscribe({
        next: () => {
          this.loadAssignments();
          this.showAssign.set(false);
          this.assignAsAdmin.set(false);
        },
        error: () => {},
      });
  }

  removeApplication(applicationId: number): void {
    this.userService.removeApplication(this.userId, applicationId).subscribe({
      next: () => this.loadAssignments(),
    });
  }
}
