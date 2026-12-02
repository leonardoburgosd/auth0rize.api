import { Routes } from '@angular/router';
import { authGuard, emailSettingsGuard, loginGuard, noAuthGuard, superAdminGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/login/login.component').then(m => m.LoginComponent),
    canActivate: [loginGuard, noAuthGuard]
  },
  {
    path: 'setup',
    loadComponent: () =>
      import('./features/setup/setup-create/setup-create.component').then(m => m.SetupCreateComponent),
    canActivate: [noAuthGuard]
  },
  {
    path: 'setup/verify',
    loadComponent: () =>
      import('./features/setup/setup-verify/setup-verify.component').then(m => m.SetupVerifyComponent)
  },
  {
    path: 'setup/email-settings',
    loadComponent: () =>
      import('./features/settings/email-settings/email-settings.component').then(m => m.EmailSettingsComponent),
    canActivate: [emailSettingsGuard],
    data: { standalone: true }
  },
  {
    path: 'setup/ai-settings',
    loadComponent: () =>
      import('./features/settings/ai-settings/ai-settings.component').then(m => m.AiSettingsComponent),
    canActivate: [emailSettingsGuard],
    data: { standalone: true }
  },
  {
    path: '',
    loadComponent: () =>
      import('./shared/layout/layout.component').then(m => m.LayoutComponent),
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent)
      },
      {
        path: 'activity',
        loadComponent: () =>
          import('./features/activity/activity-list/activity-list.component').then(m => m.ActivityListComponent)
      },
      {
        path: 'notifications',
        loadComponent: () =>
          import('./features/notifications/notification-list/notification-list.component').then(
            m => m.NotificationListComponent
          ),
        canActivate: [superAdminGuard]
      },
      {
        path: 'users',
        loadComponent: () =>
          import('./features/users/user-list/user-list.component').then(m => m.UserListComponent)
      },
      {
        path: 'users/:id',
        loadComponent: () =>
          import('./features/users/user-detail/user-detail.component').then(m => m.UserDetailComponent)
      },
      {
        path: 'domains',
        loadComponent: () =>
          import('./features/domains/domain-list/domain-list.component').then(m => m.DomainListComponent)
      },
      {
        path: 'companies',
        loadComponent: () =>
          import('./features/companies/company-list/company-list.component').then(m => m.CompanyListComponent)
      },
      {
        path: 'companies/:id/edit',
        loadComponent: () =>
          import('./features/companies/company-form/company-form.component').then(m => m.CompanyFormComponent)
      },
      {
        path: 'applications',
        loadComponent: () =>
          import('./features/applications/application-list/application-list.component').then(m => m.ApplicationListComponent)
      },
      {
        path: 'applications/:id/edit',
        loadComponent: () =>
          import('./features/applications/application-form/application-form.component').then(m => m.ApplicationFormComponent)
      },
      {
        path: 'sso',
        loadComponent: () =>
          import('./features/sso/sso-page-list/sso-page-list.component').then(m => m.SsoPageListComponent)
      },
      {
        path: 'sso/pages/:pageId/templates',
        loadComponent: () =>
          import('./features/sso/sso-template-editor/sso-template-editor.component').then(m => m.SsoTemplateEditorComponent)
      },
      {
        path: 'profile',
        loadComponent: () =>
          import('./features/profile/profile.component').then(m => m.ProfileComponent)
      },
      {
        path: 'email-settings',
        loadComponent: () =>
          import('./features/settings/email-settings/email-settings.component').then(m => m.EmailSettingsComponent),
        canActivate: [emailSettingsGuard]
      },
      {
        path: 'ai-settings',
        loadComponent: () =>
          import('./features/settings/ai-settings/ai-settings.component').then(m => m.AiSettingsComponent),
        canActivate: [emailSettingsGuard]
      },
      {
        path: 'storage-settings',
        loadComponent: () =>
          import('./features/settings/storage-settings/storage-settings.component').then(m => m.StorageSettingsComponent),
        canActivate: [emailSettingsGuard]
      },
      {
        path: 'docs',
        loadChildren: () => import('./features/docs/docs.routes').then(m => m.DOCS_ROUTES)
      }
    ]
  },
  { path: '**', redirectTo: '/dashboard' }
];
