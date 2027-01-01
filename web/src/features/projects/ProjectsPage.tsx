import { Anchor, Button, Group, Select, Stack, Title } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { Link, useNavigate } from 'react-router'
import type { ProjectListItem } from '../../api/types'
import { useProfile } from '../../auth/useProfile'
import { ProjectStatusBadge } from '../../components/badges'
import { CompletionBar } from '../../components/CompletionBar'
import { DataTable, type Column } from '../../components/DataTable'
import { SearchInput } from '../../components/SearchInput'
import { useListParams } from '../../components/useListParams'
import { formatDate } from '../../dates'
import { parseOption, projectStatusLabels, toOptions } from '../../labels'
import { canCreateProjects, useProjectActions, useProjects } from './projectApi'
import { ProjectFormDialog } from './ProjectFormDialog'

const columns: Column<ProjectListItem>[] = [
  {
    header: 'Name',
    render: (project) => (
      <Anchor component={Link} to={`/projects/${project.id}`} size="sm">
        {project.name}
      </Anchor>
    ),
  },
  { header: 'Status', render: (project) => <ProjectStatusBadge status={project.status} /> },
  { header: 'Start', render: (project) => formatDate(project.startDate) },
  { header: 'End', render: (project) => formatDate(project.endDate) },
  { header: 'Members', render: (project) => project.memberCount },
  { header: 'Completion', render: (project) => <CompletionBar percentage={project.completionPercentage} /> },
]

/** US-2.5, US-2.1 */
export function ProjectsPage() {
  const list = useListParams()
  const search = list.get('search') ?? ''
  const status = parseOption(projectStatusLabels, list.get('status'))
  const projects = useProjects(search, status, list.page)
  const { create } = useProjectActions()
  const profile = useProfile()
  const navigate = useNavigate()
  const [creating, dialog] = useDisclosure()

  return (
    <Stack>
      <Group justify="space-between">
        <Title order={1}>Projects</Title>
        {canCreateProjects(profile?.role) && <Button onClick={dialog.open}>New project</Button>}
      </Group>
      <Group align="flex-end">
        <SearchInput label="Search by name" value={search} onChange={(value) => list.set('search', value)} />
        <Select
          label="Status"
          placeholder="All except archived"
          clearable
          data={toOptions(projectStatusLabels)}
          value={status ?? null}
          onChange={(value) => list.set('status', value)}
        />
      </Group>
      <DataTable
        label="Projects"
        query={projects}
        columns={columns}
        emptyMessage="No projects found."
        page={list.page}
        onPageChange={list.setPage}
      />
      {creating && (
        <ProjectFormDialog
          onSave={async ({ name, description, startDate, endDate }) => {
            const project = await create({ name, description, startDate, endDate })
            await navigate(`/projects/${project.id}`)
          }}
          onClose={dialog.close}
        />
      )}
    </Stack>
  )
}
