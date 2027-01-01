import type { components } from './schema'

type Schemas = components['schemas']

export type LoginResult = Schemas['LoginResultDto']
export type Profile = Schemas['ProfileDto']
export type UserRole = Schemas['UserRole']
export type ProjectStatus = Schemas['ProjectStatus']
export type ProjectListItem = Schemas['ProjectListItemDto']
export type ProjectDetails = Schemas['ProjectDetailsDto']
export type ProjectMember = Schemas['ProjectMemberDto']
export type TaskStatus = Schemas['TaskItemStatus']
export type TaskPriority = Schemas['TaskPriority']
export type TaskListItem = Schemas['TaskListItemDto']
export type User = Schemas['UserDto']

export interface Paged<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}
export type TaskDetails = Schemas['TaskDetailsDto']
export type TaskComment = Schemas['TaskCommentDto']
