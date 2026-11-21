import { Routes } from '@angular/router';
import { DocsShellComponent } from './docs-shell.component';

export const DOCS_ROUTES: Routes = [
  {
    path: '',
    component: DocsShellComponent,
    children: [
      {
        path: '',
        loadComponent: () => import('./docs-home.component').then(m => m.DocsHomeComponent)
      },
      {
        path: 'integracion',
        loadComponent: () => import('./docs-integration.component').then(m => m.DocsIntegrationComponent)
      },
      {
        path: 'funcionalidades',
        loadComponent: () => import('./docs-modules.component').then(m => m.DocsModulesComponent)
      },
      {
        path: 'react',
        loadComponent: () => import('./docs-react.component').then(m => m.DocsReactComponent)
      },
      {
        path: 'angular',
        loadComponent: () => import('./docs-angular.component').then(m => m.DocsAngularComponent)
      },
      {
        path: 'dotnet',
        loadComponent: () => import('./docs-dotnet.component').then(m => m.DocsDotnetComponent)
      },
      {
        path: 'node',
        loadComponent: () => import('./docs-node.component').then(m => m.DocsNodeComponent)
      },
      {
        path: 'vue',
        loadComponent: () => import('./docs-vue.component').then(m => m.DocsVueComponent)
      },
      {
        path: 'endpoints',
        loadComponent: () => import('./docs-endpoints.component').then(m => m.DocsEndpointsComponent)
      },
      {
        path: 'seguridad',
        loadComponent: () => import('./docs-security.component').then(m => m.DocsSecurityComponent)
      },
      {
        path: 'hosting',
        loadComponent: () => import('./docs-hosting.component').then(m => m.DocsHostingComponent)
      },
      { path: '**', redirectTo: '' }
    ]
  }
];
