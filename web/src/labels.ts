import type { ProjectStatus, TaskPriority, TaskStatus, UserRole } from './api/types'

// Record makes the compiler report a value that is added to the API and has no label here.

export const roleLabels: Record<UserRole, string> = {
  Administrator: 'Administrator',
  ProjectManager: 'Project manager',
  Employee: 'Employee',
}

export const projectStatusLabels: Record<ProjectStatus, string> = {
  Planned: 'Planned',
  Active: 'Active',
  OnHold: 'On hold',
  Completed: 'Completed',
  Archived: 'Archived',
}

export const taskStatusLabels: Record<TaskStatus, string> = {
  ToDo: 'To do',
  InProgress: 'In progress',
  InReview: 'In review',
  Done: 'Done',
}

export const priorityLabels: Record<TaskPriority, string> = {
  Low: 'Low',
  Medium: 'Medium',
  High: 'High',
  Critical: 'Critical',
}

/** The labels as choices of a select field. */
export const toOptions = <T extends string>(labels: Record<T, string>) =>
  (Object.keys(labels) as T[]).map((value) => ({ value, label: labels[value] }))

/** The value, if it is one the labels know. Use it for text that anyone can change, such as the URL. */
export const parseOption = <T extends string>(labels: Record<T, string>, value: string | null): T | undefined =>
  value !== null && Object.hasOwn(labels, value) ? (value as T) : undefined
