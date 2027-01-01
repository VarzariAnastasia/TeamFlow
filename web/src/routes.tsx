import type { RouteObject } from 'react-router'
import { LoginPage } from './auth/LoginPage'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { Layout } from './components/Layout'
import { NotFoundPage } from './components/NotFoundPage'
import { DashboardPage } from './features/dashboard/DashboardPage'
import { ProjectPage } from './features/projects/ProjectPage'
import { ProjectsPage } from './features/projects/ProjectsPage'
import { MyTasksPage } from './features/tasks/MyTasksPage'
import { TaskPage } from './features/tasks/TaskPage'

export const routes: RouteObject[] = [
  { path: '/login', element: <LoginPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      {
        element: <Layout />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: 'my-tasks', element: <MyTasksPage /> },
          { path: 'tasks/:id', element: <TaskPage /> },
          { path: 'projects', element: <ProjectsPage /> },
          { path: 'projects/:id', element: <ProjectPage /> },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]
