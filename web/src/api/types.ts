import type { components } from './schema'

type Schemas = components['schemas']

export type LoginResult = Schemas['LoginResultDto']
export type Profile = Schemas['ProfileDto']
export type UserRole = Schemas['UserRole']
