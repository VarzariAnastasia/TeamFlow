import { screen, waitFor, within } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { beforeEach, expect, test, vi } from 'vitest'
import type { ProjectDetails, TaskComment, TaskDetails, TaskListItem } from '../../api/types'
import { formatDate, formatDateTime, todayUtc } from '../../dates'
import { openAs } from '../../test/renderApp'
import { API, paged, paula, problem, server } from '../../test/server'

const TASK = `${API}/api/tasks/t1`

const alice = { id: 'u-alice', name: 'Alice Ionescu', role: 'Employee' } as const
const website: ProjectDetails = {
  id: 'p1',
  name: 'Website',
  description: null,
  startDate: '2026-12-01T00:00:00',
  endDate: null,
  status: 'Active',
  createdByName: paula.name,
  members: [
    { userId: paula.id, name: paula.name, role: paula.role },
    { userId: alice.id, name: alice.name, role: alice.role },
  ],
  taskCounts: [],
  completionPercentage: 0,
}
const comment = (id: string, content: string, changes: Partial<TaskComment> = {}): TaskComment => ({
  id,
  userId: alice.id,
  authorName: alice.name,
  content,
  createdAt: '2026-12-20T10:00:00Z',
  updatedAt: null,
  canEdit: false,
  canDelete: false,
  ...changes,
})
const details: TaskDetails = {
  id: 't1',
  projectId: 'p1',
  projectName: 'Website',
  title: 'Write tests',
  description: 'For every rule',
  assignedToUserId: alice.id,
  assigneeName: alice.name,
  createdByUserId: paula.id,
  createdByName: paula.name,
  status: 'InProgress',
  priority: 'High',
  dueDate: '2026-12-24',
  isOverdue: true,
  createdAt: '2026-12-10T10:00:00Z',
  updatedAt: '2026-12-20T10:00:00.1234567Z',
  completedAt: null,
  isArchived: false,
  comments: [],
}
const listItem = (title: string, changes: Partial<TaskListItem> = {}): TaskListItem => ({
  id: title,
  title,
  projectId: 'p1',
  projectName: 'Website',
  assignedToUserId: alice.id,
  assigneeName: alice.name,
  status: 'ToDo',
  priority: 'Medium',
  dueDate: null,
  isOverdue: false,
  updatedAt: '2026-12-20T10:00:00Z',
  ...changes,
})
const noContent = () => new HttpResponse(null, { status: 204 })

/** What the API has now. Tests change it, and the handlers below answer with it. */
let project: ProjectDetails
let task: TaskDetails
let tasks: TaskListItem[]
/** The query strings of the list requests, and the bodies of the changes. */
let queries: URLSearchParams[]
const sent = vi.fn()

beforeEach(() => {
  project = website
  task = details
  tasks = [listItem('Write tests', { id: 't1' })]
  queries = []
  sent.mockReset()
  const list = ({ request }: { request: Request }) => {
    queries.push(new URL(request.url).searchParams)
    return HttpResponse.json(paged(tasks))
  }
  server.use(
    http.get(`${API}/api/projects/p1`, () => HttpResponse.json(project)),
    http.get(TASK, () => HttpResponse.json(task)),
    http.get(`${API}/api/tasks`, list),
    http.get(`${API}/api/dashboard/my-tasks`, list),
  )
})

const openTask = (user: Parameters<typeof openAs>[0]) => openAs(user, '/tasks/t1')
const section = async (name: string) => within(await screen.findByRole('region', { name }))

test('my tasks lists my tasks with their project', async () => {
  // US-3.7
  tasks = [listItem('Write tests', { priority: 'High', dueDate: '2026-12-24', isOverdue: true })]
  openAs(alice, '/my-tasks?priority=High&overdue=true&sort=-priority')

  const row = within((await screen.findAllByRole('row'))[1])

  expect(row.getByRole('link', { name: 'Write tests' })).toBeVisible()
  expect(row.getByRole('link', { name: 'Website' })).toHaveAttribute('href', '/projects/p1')
  expect(row.getByText(`${formatDate('2026-12-24')} (overdue)`)).toBeVisible()
  expect(Object.fromEntries(queries.at(-1)!)).toEqual({
    Priority: 'High',
    IsOverdue: 'true',
    SortBy: 'priority',
    SortDirection: 'desc',
    Page: '1',
  })
})

test('the status can be changed in my tasks, and a finished task leaves the list', async () => {
  // US-3.4, AC-3.7.1, AC-UI-3
  tasks = [listItem('Write tests', { id: 't1' }), listItem('Fix bug')]
  server.use(
    http.patch(`${TASK}/status`, async ({ request }) => {
      sent(await request.json())
      tasks = tasks.slice(1)
      return noContent()
    }),
  )
  const { user } = openAs(alice, '/my-tasks')

  await user.selectOptions(await screen.findByLabelText('Status of Write tests'), 'Done')

  await waitFor(() => expect(screen.queryByText('Write tests')).not.toBeInTheDocument())
  expect(screen.getByText('Fix bug')).toBeVisible()
  expect(sent).toHaveBeenCalledExactlyOnceWith({ status: 'Done' })
})

test('a refused status change shows why and keeps the old status', async () => {
  // AC-UI-2
  server.use(http.patch(`${TASK}/status`, () => problem(409, 'Conflict', 'Cannot modify an archived project.')))
  const { user } = openAs(alice, '/my-tasks')

  await user.selectOptions(await screen.findByLabelText('Status of Write tests'), 'Done')

  expect(await screen.findByText('Cannot modify an archived project.')).toBeVisible()
  expect(screen.getByLabelText('Status of Write tests')).toHaveValue('ToDo')
})

test('a new task appears in the task list of the project without a reload', async () => {
  // US-3.1, US-3.2, AC-UI-3, §7.4
  server.use(
    http.post(`${API}/api/tasks`, async ({ request }) => {
      sent(await request.json())
      tasks = [...tasks, listItem('Fix bug')]
      return HttpResponse.json({ id: 't2' }, { status: 201 })
    }),
  )
  const { user } = openAs({}, '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'New task' }))
  const dialog = within(await screen.findByRole('dialog'))
  expect(dialog.getByLabelText('Priority')).toHaveValue('Medium')
  await user.type(dialog.getByLabelText(/Title/), ' Fix bug ')
  await user.selectOptions(dialog.getByLabelText('Assignee'), 'Alice Ionescu')
  await user.type(dialog.getByLabelText('Due date'), todayUtc())
  await user.click(dialog.getByRole('button', { name: 'Create task' }))

  expect(await screen.findByRole('link', { name: 'Fix bug' })).toBeVisible()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(sent).toHaveBeenCalledExactlyOnceWith({
    projectId: 'p1',
    title: 'Fix bug',
    description: null,
    assignedToUserId: alice.id,
    priority: 'Medium',
    dueDate: todayUtc(),
  })
})

test('an invalid new task is not sent', async () => {
  // AC-UI-4, AC-3.1.2, AC-3.1.3, §7.4
  server.use(http.post(`${API}/api/tasks`, sent))
  const { user } = openAs({}, '/projects/p1')

  await user.click(await screen.findByRole('button', { name: 'New task' }))
  const dialog = within(await screen.findByRole('dialog'))
  await user.type(dialog.getByLabelText('Due date'), '2020-01-01')
  await user.click(dialog.getByRole('button', { name: 'Create task' }))

  expect(await dialog.findByText('Title is required')).toBeVisible()
  await user.type(dialog.getByLabelText(/Title/), 'Fix bug')
  await user.click(dialog.getByRole('button', { name: 'Create task' }))
  expect(await dialog.findByText('Due date cannot be in the past')).toBeVisible()
  expect(sent).not.toHaveBeenCalled()
})

test('the details show every field', async () => {
  // AC-3.8.1
  task = { ...details, status: 'Done', isOverdue: false, completedAt: '2026-12-21T09:30:00Z' }
  openTask(alice)

  const fields = await section('Details')

  expect(screen.getByRole('heading', { name: 'Write tests', level: 1 })).toBeVisible()
  expect(screen.getByRole('link', { name: '← Website' })).toHaveAttribute('href', '/projects/p1')
  const texts = ['For every rule', 'High', 'Alice Ionescu', 'Paula Popescu', formatDate('2026-12-24')]
  for (const text of [...texts, formatDateTime(details.createdAt), formatDateTime('2026-12-21T09:30:00Z')]) {
    expect(fields.getByText(text)).toBeVisible()
  }
})

test('a task that is missing or not visible is explained', async () => {
  // AC-3.8.2
  server.use(http.get(TASK, () => problem(404, 'Not found', "Task 't1' was not found.")))
  openTask(alice)
  expect(await screen.findByRole('alert')).toHaveTextContent('This task does not exist')
})

test('an employee can only change the status, and only of their own task', async () => {
  // AC-3.3.2, AC-3.4.2, AC-UI-5
  openTask(alice)
  expect(await screen.findByLabelText('Status of Write tests')).toHaveValue('InProgress')
  expect(screen.queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Archive' })).not.toBeInTheDocument()
})

test('an employee cannot change the status of the task of someone else', async () => {
  // AC-3.4.2, AC-UI-5
  openTask({ id: 'u-bob', role: 'Employee' })
  // The comment form appears once everything that decides about the buttons is loaded.
  await screen.findByLabelText('Add a comment')
  expect(screen.queryByLabelText('Status of Write tests')).not.toBeInTheDocument()
  expect(screen.getByText('In progress')).toBeVisible()
})

test('editing sends the version that was loaded and shows the result', async () => {
  // AC-3.3.1, AC-3.2.4, BR-T5
  server.use(
    http.put(TASK, async ({ request }) => {
      sent(await request.json())
      task = { ...details, title: 'Write more tests', assignedToUserId: null, assigneeName: null }
      return noContent()
    }),
  )
  const { user } = openTask({})

  await user.click(await screen.findByRole('button', { name: 'Edit' }))
  const dialog = within(await screen.findByRole('dialog'))
  await user.clear(dialog.getByLabelText(/Title/))
  await user.type(dialog.getByLabelText(/Title/), 'Write more tests')
  await user.selectOptions(dialog.getByLabelText('Assignee'), 'Unassigned')
  await user.click(dialog.getByRole('button', { name: 'Save' }))

  expect(await screen.findByRole('heading', { name: 'Write more tests' })).toBeVisible()
  expect(screen.getByText('Unassigned')).toBeVisible()
  expect(sent).toHaveBeenCalledExactlyOnceWith({
    title: 'Write more tests',
    description: 'For every rule',
    assignedToUserId: null,
    priority: 'High',
    dueDate: '2026-12-24',
    updatedAt: details.updatedAt,
  })
})

test('a conflict is shown, never overwritten, and reopening the form has the newer task', async () => {
  // AC-3.3.3, §7.4
  const reason = 'The task was changed by someone else. Reload it and try again.'
  const newer = { ...details, title: 'Changed by Bob', updatedAt: '2026-12-21T10:00:00Z' }
  server.use(
    http.put(TASK, async ({ request }) => {
      sent(((await request.json()) as { updatedAt: string }).updatedAt)
      task = newer
      return problem(409, 'Conflict', reason)
    }),
  )
  const { user } = openTask({})

  await user.click(await screen.findByRole('button', { name: 'Edit' }))
  await user.click(await screen.findByRole('button', { name: 'Save' }))
  expect(await screen.findByText(reason)).toBeVisible()
  // Saving again, now that the page behind the form has loaded the newer task, must not get through either.
  await screen.findByText('Changed by Bob')
  await user.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(sent).toHaveBeenCalledTimes(2))
  expect(sent.mock.calls).toEqual([[details.updatedAt], [details.updatedAt]])

  await user.click(await screen.findByRole('button', { name: 'Cancel' }))
  await user.click(await screen.findByRole('button', { name: 'Edit' }))
  expect(await screen.findByLabelText(/Title/)).toHaveValue('Changed by Bob')
})

test('an assignee who left the project stays selected', async () => {
  task = { ...details, assignedToUserId: 'u-former', assigneeName: 'Former Member', status: 'Done' }
  const { user } = openTask({})

  await user.click(await screen.findByRole('button', { name: 'Edit' }))

  expect(within(await screen.findByRole('dialog')).getByLabelText('Assignee')).toHaveDisplayValue('Former Member')
})

test('an archived task is read-only', async () => {
  // US-3.5, AC-3.5.2
  server.use(
    http.delete(TASK, () => {
      task = { ...details, isArchived: true }
      return noContent()
    }),
  )
  const { user } = openTask({})

  await user.click(await screen.findByRole('button', { name: 'Archive' }))
  await user.click(await screen.findByRole('button', { name: 'Archive task' }))

  expect(await screen.findByText('This task is archived and can no longer be changed.')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
  expect(screen.queryByLabelText('Status of Write tests')).not.toBeInTheDocument()
  expect(screen.queryByLabelText('Add a comment')).not.toBeInTheDocument()
})

test('a task in an archived project is read-only', async () => {
  // BR-T9, BR-C4
  project = { ...website, status: 'Archived' }
  openTask({ role: 'Administrator' })

  expect(await screen.findByText(/The project of this task is archived/)).toBeVisible()
  expect(screen.queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
  expect(screen.queryByLabelText('Status of Write tests')).not.toBeInTheDocument()
  expect(screen.queryByLabelText('Add a comment')).not.toBeInTheDocument()
})

test('comments keep the order of the API, and only allowed buttons are shown', async () => {
  // US-4.2
  task = {
    ...details,
    comments: [
      comment('c1', 'First'),
      comment('c2', 'Second', { canDelete: true, updatedAt: '2026-12-21T10:00:00Z' }),
      comment('c3', 'Third', { canEdit: true, canDelete: true }),
    ],
  }
  openTask(alice)

  const articles = (await (await section('Comments')).findAllByRole('article')).map((article) => within(article))

  expect(articles.map((article) => article.queryByText(/First|Second|Third/)?.textContent)).toEqual(['First', 'Second', 'Third'])
  expect(articles.map((article) => article.queryAllByRole('button').map((button) => button.textContent))).toEqual([
    [],
    ['Delete'],
    ['Edit', 'Delete'],
  ])
  expect(articles[1].getByText(/edited/)).toBeVisible()
  expect(articles[0].queryByText(/edited/)).not.toBeInTheDocument()
})

test('a comment can be added, edited and deleted', async () => {
  // US-4.1, US-4.3, AC-UI-3
  const own = { canEdit: true, canDelete: true }
  server.use(
    http.post(`${TASK}/comments`, async ({ request }) => {
      const { content } = (await request.json()) as { content: string }
      task = { ...details, comments: [comment('c1', content, own)] }
      return HttpResponse.json(task.comments[0], { status: 201 })
    }),
    http.put(`${API}/api/comments/c1`, async ({ request }) => {
      const { content } = (await request.json()) as { content: string }
      task = { ...details, comments: [comment('c1', content, { ...own, updatedAt: '2026-12-21T10:00:00Z' })] }
      return noContent()
    }),
    http.delete(`${API}/api/comments/c1`, () => {
      task = details
      return noContent()
    }),
  )
  const { user } = openTask(alice)

  await user.click(await screen.findByRole('button', { name: 'Comment' }))
  expect(await screen.findByText('Comment is required')).toBeVisible()
  await user.type(screen.getByLabelText('Add a comment'), ' Looks good ')
  await user.click(screen.getByRole('button', { name: 'Comment' }))
  const article = within(await screen.findByRole('article', { name: 'Comment by Alice Ionescu' }))
  expect(article.getByText('Looks good')).toBeVisible()
  await waitFor(() => expect(screen.getByLabelText('Add a comment')).toHaveValue(''))

  await user.click(article.getByRole('button', { name: 'Edit' }))
  await user.type(await screen.findByLabelText('Edit comment'), ' to me')
  await user.click(screen.getByRole('button', { name: 'Save' }))
  expect(await screen.findByText('Looks good to me')).toBeVisible()
  await waitFor(() => expect(screen.queryByLabelText('Edit comment')).not.toBeInTheDocument())

  await user.click(screen.getByRole('button', { name: 'Delete' }))
  await user.click(await screen.findByRole('button', { name: 'Delete comment' }))
  expect(await screen.findByText('No comments yet.')).toBeVisible()
})
