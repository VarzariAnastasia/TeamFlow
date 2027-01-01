import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Group, Modal, NativeSelect, Stack, Textarea, TextInput } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { showFieldErrors } from '../../api/formErrors'
import type { ProjectDetails, ProjectStatus } from '../../api/types'
import { ErrorMessage } from '../../components/ErrorMessage'
import { toDateInput } from '../../dates'
import { projectStatusLabels, toOptions } from '../../labels'
import type { ProjectInput } from './projectApi'

// The limits of §3.3 and BR-P2. The API checks them again.
const schema = z
  .object({
    name: z.string().trim().min(1, 'Name is required').max(200, 'Name cannot exceed 200 characters'),
    description: z.string().trim().max(4000, 'Description cannot exceed 4000 characters'),
    startDate: z.string().min(1, 'Start date is required'),
    endDate: z.string(),
    status: z.enum(['Planned', 'Active', 'OnHold', 'Completed']),
  })
  .refine((form) => !form.endDate || !form.startDate || form.endDate >= form.startDate, {
    path: ['endDate'],
    message: 'End date cannot be earlier than start date',
  })

type ProjectForm = z.infer<typeof schema>

const fields = ['name', 'description', 'startDate', 'endDate', 'status'] as const

// Archiving is a separate action (BR-P9).
const statusOptions = toOptions(projectStatusLabels).filter(({ value }) => value !== 'Archived')

interface Props {
  /** Without a project, the dialog creates one. */
  project?: ProjectDetails
  onSave: (input: ProjectInput & { status: ProjectStatus }) => Promise<unknown>
  onClose: () => void
}

/** Render it only while it is open. */
export function ProjectFormDialog({ project, onSave, onClose }: Props) {
  const [message, setMessage] = useState<string | null>(null)
  const { register, handleSubmit, setError, formState } = useForm<ProjectForm>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: project?.name ?? '',
      description: project?.description ?? '',
      startDate: toDateInput(project?.startDate ?? null),
      endDate: toDateInput(project?.endDate ?? null),
      status: project && project.status !== 'Archived' ? project.status : 'Planned',
    },
  })

  const save = useMutation({
    mutationFn: (form: ProjectForm) =>
      onSave({ ...form, description: form.description || null, endDate: form.endDate || null }),
    onMutate: () => setMessage(null),
    onSuccess: onClose,
    onError: (error) => setMessage(showFieldErrors(error, fields, setError)),
  })

  const errors = formState.errors
  return (
    <Modal opened onClose={onClose} title={project ? 'Edit project' : 'New project'}>
      <form onSubmit={handleSubmit((form) => save.mutate(form))} noValidate>
        <Stack>
          {message && <ErrorMessage message={message} />}
          <TextInput label="Name" required data-autofocus error={errors.name?.message} {...register('name')} />
          <Textarea label="Description" autosize minRows={3} maxRows={10} error={errors.description?.message} {...register('description')} />
          <Group grow align="flex-start">
            <TextInput label="Start date" type="date" required error={errors.startDate?.message} {...register('startDate')} />
            <TextInput label="End date" type="date" error={errors.endDate?.message} {...register('endDate')} />
          </Group>
          {project && (
            <NativeSelect label="Status" data={statusOptions} error={errors.status?.message} {...register('status')} />
          )}
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              Cancel
            </Button>
            <Button type="submit" loading={save.isPending}>
              {project ? 'Save' : 'Create project'}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
