import { screen, waitFor, within } from '@testing-library/react'
import { delay, http, HttpResponse } from 'msw'
import { beforeEach, expect, test, vi } from 'vitest'
import type { Paged, ProjectDetails, ProjectListItem, TaskListItem, User, UserRole } from '../../api/types'
import { startSession } from '../../auth/session'
import { formatDate } from '../../dates'
import { renderApp } from '../../test/renderApp'
import { API, loginResult, paula, problem, server } from '../../test/server'

const PROJECT = `${API}/api/projects/p1`

const alice = { userId: 'u-alice', name: 'Alice Ionescu', role: 'Employee' } as const
const website: ProjectDetails = {
  id: 'p1',
  name: 'Website',
  description: 'A new website',
  startDate: '2026-12-01T00:00:00',
  endDate: null,
  status: 'Active',
  createdByName: 'Paula Popescu',
  members: [{ userId: paula.id, name: paula.name, role: paula.role }, alice],
  taskCounts: [
    { status: 'ToDo', count: 3 },
    { status: 'InProgress', count: 0 },
    { status: 'InReview', count: 0 },
    { status: 'Done', count: 1 },
  ],
  completionPercentage: 25,
}
const listItem = (name: string, id = name): ProjectListItem => ({
  id,
  name,
  status: 'Active',
  startDate: '2026-12-01T00:00:00',
  endDate: '2027-03-31T00:00:00',
  memberCount: 2,
  completionPercentage: 25,
})
const task: TaskListItem = {
  id: 't1',
  title: 'Write tests',
  projectId: 'p1',
  projectName: 'Website',
  assignedToUserId: alice.userId,
  assigneeName: alice.name,
  status: 'InProgress',
  priority: 'High',
  dueDate: '2026-12-24',
  isOverdue: true,
  updatedAt: '2026-12-20T10:00:00Z',
}
const paged = <T,>(items: T[], totalCount = items.length): Paged<T> => ({ items, totalCount, page: 1, pageSize: 20 })

/** What the API has now. Tests change it, and the handlers below answer with it. */
let projects: ProjectListItem[]
let project: ProjectDetails
/** The query strings of the list requests. */
let projectQueries: URLSearchParams[]
let taskQueries: URLSearchParams[]

beforeEach(() => {
  projects = [listItem('Website', 'p1'), listItem('Mobile app')]
  project = website
  projectQueries = []
  taskQueries = []
  server.use(
    http.get(`${API}/api/projects`, ({ request }) => {
      projectQueries.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(projects))
    }),
    http.get(PROJECT, () => HttpResponse.json(project)),
    http.get(`${API}/api/tasks`, ({ request }) => {
      taskQueries.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged([task]))
    }),
  )
})

function openAs(role: UserRole, url: string) {
  const profile = { ...paula, role }
  server.use(http.get(`${API}/api/auth/me`, () => HttpResponse.json(profile)))
  startSession(loginResult(profile))
  return renderApp(url)
}

const projectTitle = (name = 'Website') => screen.findByRole('heading', { name, level: 1 })
const lastOf = (queries: URLSearchParams[]) => Object.fromEntries(queries.at(-1)!)

test('the list shows a row per project', async () => {
  // AC-2.5.3
  openAs('Employee', '/projects')

  const rows = within(await screen.findByRole('table', { name: 'Projects' })).getAllByRole('row')

  expect(rows).toHaveLength(3)
  for (const text of ['Website', 'Active', formatDate('2026-12-01'), formatDate('2027-03-31'), '2', '25%']) {
    expect(within(rows[1]).getByText(text)).toBeVisible()
  }
})

test('the list shows that it is loading, and that it is empty', async () => {
  // AC-UI-1
  server.use(
    http.get(`${API}/api/projects`, async () => {
      await delay(50)
      return HttpResponse.json(paged([]))
    }),
  )
  openAs('Employee', '/projects')

  expect(await screen.findByRole('status', { name: 'Loading' })).toBeVisible()
  expect(await screen.findByText('No projects found.')).toBeVisible()
})

test('a failed list shows the error and can be tried again', async () => {
  // AC-UI-2
  server.use(http.get(`${API}/api/projects`, () => problem(500, 'An unexpected error occurred'), { once: true }))
  const { user } = openAs('Employee', '/projects')

  expect(await screen.findByRole('alert')).toHaveTextContent('An unexpected error occurred')
  await user.click(screen.getByRole('button', { name: 'Try again' }))

  expect(await screen.findByRole('table', { name: 'Projects' })).toBeVisible()
})

test('filters and page come from the URL', async () => {
  // AC-UI-6
  openAs('Employee', '/projects?search=web&status=Archived&page=2')
  await screen.findByRole('table')
  expect(lastOf(projectQueries)).toEqual({ Search: 'web', Status: 'Archived', Page: '2' })
  expect(screen.getByLabelText('Search by name')).toHaveValue('web')
})

test('unknown filter values in the URL are ignored', async () => {
  openAs('Employee', '/projects?status=Nonsense&page=-3')
  await screen.findByRole('table')
  expect(lastOf(projectQueries)).toEqual({ Page: '1' })
})

test('changing a filter updates the URL and starts at the first page', async () => {
  // AC-2.5.2, AC-UI-6
  const { router, user } = openAs('Employee', '/projects?page=2')

  await user.type(await screen.findByLabelText('Search by name'), 'mob')
  await waitFor(() => expect(router.state.location.search).toBe('?search=mob'))
  await user.click(screen.getByRole('combobox', { name: 'Status' }))
  await user.click(await screen.findByRole('option', { name: 'On hold' }))

  await waitFor(() => expect(lastOf(projectQueries)).toEqual({ Search: 'mob', Status: 'OnHold', Page: '1' }))
  expect(router.state.location.search).toBe('?search=mob&status=OnHold')
})

test('another page can be chosen', async () => {
  // AC-2.5.4
  server.use(http.get(`${API}/api/projects`, () => HttpResponse.json(paged(projects, 45))))
  const { router, user } = openAs('Employee', '/projects')

  await user.click(await screen.findByRole('button', { name: '3' }))

  await waitFor(() => expect(router.state.location.search).toBe('?page=3'))
})

test('an employee does not see the buttons that change projects', async () => {
  // AC-UI-5, §4
  project = { ...website, status: 'Completed' }
  const { user } = openAs('Employee', '/projects')
  await user.click(await screen.findByRole('link', { name: 'Website' }))
  await projectTitle()

  for (const name of ['New project', 'Edit', 'Archive', 'Add members', 'Remove Alice Ionescu']) {
    expect(screen.queryByRole('button', { name })).not.toBeInTheDocument()
  }
})

test('creating a project opens it, and the list includes it without a reload', async () => {
  // US-2.1, AC-UI-3
  const sent = vi.fn()
  server.use(
    http.post(`${API}/api/projects`, async ({ request }) => {
      sent(await request.json())
      projects = [...projects, listItem('Website 2')]
      return HttpResponse.json({ id: 'p1' }, { status: 201 })
    }),
  )
  const { router, user } = openAs('ProjectManager', '/projects')
  await screen.findByRole('table')

  await user.click(screen.getByRole('button', { name: 'New project' }))
  await user.type(await screen.findByLabelText(/Name/), ' Website 2 ')
  await user.type(screen.getByLabelText(/Start date/), '2027-01-04')
  await user.click(screen.getByRole('button', { name: 'Create project' }))

  await projectTitle()
  expect(router.state.location.pathname).toBe('/projects/p1')
  expect(sent).toHaveBeenCalledExactlyOnceWith({
    name: 'Website 2',
    description: null,
    startDate: '2027-01-04',
    endDate: null,
  })
  await user.click(screen.getByRole('link', { name: '← All projects' }))
  expect(await screen.findByRole('link', { name: 'Website 2' })).toBeVisible()
})

test('an invalid project is not sent', async () => {
  // AC-UI-4, AC-2.1.2, AC-2.1.3
  const sent = vi.fn()
  server.use(http.post(`${API}/api/projects`, sent))
  const { user } = openAs('ProjectManager', '/projects')

  await user.click(await screen.findByRole('button', { name: 'New project' }))
  await user.click(await screen.findByRole('button', { name: 'Create project' }))
  expect(await screen.findByText('Name is required')).toBeVisible()
  expect(screen.getByText('Start date is required')).toBeVisible()

  await user.type(screen.getByLabelText(/Name/), 'Website')
  await user.type(screen.getByLabelText(/Start date/), '2027-01-04')
  await user.type(screen.getByLabelText(/End date/), '2027-01-03')
  await user.click(screen.getByRole('button', { name: 'Create project' }))
  expect(await screen.findByText('End date cannot be earlier than start date')).toBeVisible()
  expect(sent).not.toHaveBeenCalled()
})

test('validation errors of the API appear next to their field', async () => {
  // AC-UI-2
  server.use(http.put(PROJECT, () => problem(400, 'One or more fields are invalid', undefined, { name: ['Name is taken.'] })))
  const { user } = openAs('ProjectManager', '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'Edit' }))
  await user.click(await screen.findByRole('button', { name: 'Save' }))

  expect(await screen.findByText('Name is taken.')).toBeVisible()
  expect(screen.getByLabelText(/Name/)).toBeInvalid()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
})

test('the details show dates, progress, members and tasks', async () => {
  // AC-2.6.1, AC-3.6.5
  openAs('Employee', '/projects/p1')
  await projectTitle()

  const details = within(screen.getByRole('region', { name: 'Details' }))
  expect(details.getByText('A new website')).toBeVisible()
  expect(details.getByText('Created by Paula Popescu')).toBeVisible()
  expect(details.getByText('25%')).toBeVisible()
  expect(details.getByText('To do: 3')).toBeVisible()
  expect(details.getByText('In progress: 0')).toBeVisible()
  expect(within(screen.getByRole('region', { name: 'Members' })).getByText('Alice Ionescu')).toBeVisible()
  const row = within(await screen.findByRole('table', { name: 'Tasks' })).getAllByRole('row')[1]
  for (const text of ['Write tests', 'Alice Ionescu', 'In progress', 'High', `${formatDate('2026-12-24')} (overdue)`]) {
    expect(within(row).getByText(text)).toBeVisible()
  }
})

test('a project that is missing or not visible is explained', async () => {
  // AC-2.6.2
  server.use(http.get(PROJECT, () => problem(404, 'Not found', "Project 'p1' was not found.")))
  openAs('Employee', '/projects/p1')
  expect(await screen.findByRole('alert')).toHaveTextContent('This project does not exist, or you are not a member of it.')
})

test('tasks are filtered and sorted through the URL', async () => {
  // AC-3.6.1, AC-3.6.2, AC-UI-6
  const { router, user } = openAs('Employee', `/projects/p1?status=ToDo&priority=High&assignee=${alice.userId}&overdue=true`)
  await screen.findByRole('table', { name: 'Tasks' })
  const filters = { ProjectId: 'p1', Status: 'ToDo', Priority: 'High', AssignedToUserId: alice.userId, IsOverdue: 'true' }
  expect(lastOf(taskQueries)).toEqual({ ...filters, SortBy: 'dueDate', SortDirection: 'asc', Page: '1' })

  const sortByTitle = () => user.click(screen.getByRole('button', { name: 'Title' }))
  await sortByTitle()
  await waitFor(() => expect(router.state.location.search).toContain('sort=title'))
  await sortByTitle()

  await waitFor(() => expect(lastOf(taskQueries)).toEqual({ ...filters, SortBy: 'title', SortDirection: 'desc', Page: '1' }))
  expect(screen.getByRole('columnheader', { name: 'Title' })).toHaveAttribute('aria-sort', 'descending')
})

test('editing a project saves it and shows the new details', async () => {
  // AC-2.2.1, AC-UI-3
  const sent = vi.fn()
  server.use(
    http.put(PROJECT, async ({ request }) => {
      sent(await request.json())
      project = { ...website, name: 'New website', status: 'OnHold' }
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const { user } = openAs('ProjectManager', '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'Edit' }))
  const name = await screen.findByLabelText(/Name/)
  expect(screen.getByLabelText(/Start date/)).toHaveValue('2026-12-01')
  const status = within(screen.getByRole('dialog')).getByLabelText('Status')
  expect(within(status).queryByRole('option', { name: 'Archived' })).not.toBeInTheDocument()
  await user.clear(name)
  await user.type(name, 'New website')
  await user.selectOptions(status, 'On hold')
  await user.click(screen.getByRole('button', { name: 'Save' }))

  expect(await projectTitle('New website')).toBeVisible()
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  expect(sent).toHaveBeenCalledExactlyOnceWith({
    name: 'New website',
    description: 'A new website',
    startDate: '2026-12-01',
    endDate: null,
    status: 'OnHold',
  })
})

test('only a completed project can be archived, and then it is read-only', async () => {
  // US-2.3, BR-P6, BR-P7
  project = { ...website, status: 'Completed' }
  server.use(
    http.patch(`${PROJECT}/archive`, () => {
      project = { ...website, status: 'Archived' }
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const { user } = openAs('ProjectManager', '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'Archive' }))
  await user.click(await screen.findByRole('button', { name: 'Archive project' }))

  expect(await screen.findByText('This project is archived and can no longer be changed.')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Add members' })).not.toBeInTheDocument()
})

test('an active project has no archive button', async () => {
  // BR-P6
  openAs('Administrator', '/projects/p1')
  await screen.findByRole('button', { name: 'Edit' })
  expect(screen.queryByRole('button', { name: 'Archive' })).not.toBeInTheDocument()
})

test('people who are not members yet can be added', async () => {
  // AC-2.4.1, BR-P10, BR-P11
  const person = (id: string, firstName: string): User => ({
    id,
    firstName,
    lastName: 'Ionescu',
    email: `${firstName.toLowerCase()}@example.com`,
    role: 'Employee',
    isActive: true,
    createdAt: '2026-12-01T00:00:00Z',
  })
  const added = vi.fn()
  server.use(
    http.get(`${API}/api/users`, ({ request }) => {
      expect(new URL(request.url).searchParams.get('IsActive')).toBe('true')
      return HttpResponse.json(paged([person(alice.userId, 'Alice'), person('u-bob', 'Bob')]))
    }),
    http.post(`${PROJECT}/members`, async ({ request }) => {
      added(await request.json())
      project = { ...website, members: [...website.members, { userId: 'u-bob', name: 'Bob Ionescu', role: 'Employee' }] }
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const { user } = openAs('ProjectManager', '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'Add members' }))
  const addBob = await screen.findByRole('button', { name: 'Add Bob Ionescu' })
  expect(screen.queryByRole('button', { name: 'Add Alice Ionescu' })).not.toBeInTheDocument()
  await user.click(addBob)

  expect(await screen.findByText('Nobody else to add.')).toBeVisible()
  expect(added).toHaveBeenCalledExactlyOnceWith({ userId: 'u-bob' })
  expect(screen.getByText('Members (3)')).toBeInTheDocument()
})

test('a refused removal shows the reason of the API, and a successful one updates the members', async () => {
  // AC-2.4.4, AC-UI-2, AC-UI-3
  const reason = 'Reassign or complete the open tasks of this member first.'
  server.use(
    http.delete(`${PROJECT}/members/${alice.userId}`, () => problem(409, 'Conflict', reason), { once: true }),
    http.delete(`${PROJECT}/members/${alice.userId}`, () => {
      project = { ...website, members: website.members.slice(0, 1) }
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const { user } = openAs('ProjectManager', '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'Remove Alice Ionescu' }))
  await user.click(await screen.findByRole('button', { name: 'Remove member' }))
  expect(await screen.findByRole('alert')).toHaveTextContent(reason)

  await user.click(screen.getByRole('button', { name: 'Remove member' }))
  expect(await screen.findByText('Members (1)')).toBeVisible()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
})
