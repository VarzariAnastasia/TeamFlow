import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Group, Modal, NativeSelect, Stack, Textarea, TextInput } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { showFieldErrors } from '../../api/formErrors'
import type { ProjectMember, TaskDetails } from '../../api/types'
import { ErrorMessage } from '../../components/ErrorMessage'
import { toDateInput, todayUtc } from '../../dates'
import { priorityLabels, toOptions } from '../../labels'
import type { TaskInput } from './taskApi'

// The limits of §3.3. The API checks them again.
const editSchema = z.object({
  title: z.string().trim().min(1, 'Title is required').max(200, 'Title cannot exceed 200 characters'),
  description: z.string().trim().max(4000, 'Description cannot exceed 4000 characters'),
  assignedToUserId: z.string(),
  priority: z.enum(['Low', 'Medium', 'High', 'Critical']),
  dueDate: z.string(),
})

// BR-T5. An existing task may keep a due date that has passed.
const createSchema = editSchema.refine((form) => !form.dueDate || form.dueDate >= todayUtc(), {
  path: ['dueDate'],
  message: 'Due date cannot be in the past',
})

type TaskForm = z.infer<typeof editSchema>

const fields = ['title', 'description', 'assignedToUserId', 'priority', 'dueDate'] as const

interface Props {
  /** Without a task, the dialog creates one. */
  task?: TaskDetails
  /** The members of the project: only they can be assigned (BR-T4). */
  members: ProjectMember[]
  /** updatedAt is the version of the task when the dialog was opened. */
  onSave: (input: TaskInput, updatedAt: string) => Promise<unknown>
  onClose: () => void
}

/** Render it only while it is open. */
export function TaskFormDialog({ task, members, onSave, onClose }: Props) {
  // The page may load a newer version while the form is open. Saving must still be compared with the one that
  // filled the form, or it would silently overwrite the other change (AC-3.3.3).
  const [original] = useState(task)
  const [message, setMessage] = useState<string | null>(null)
  const { register, handleSubmit, setError, formState } = useForm<TaskForm>({
    resolver: zodResolver(original ? editSchema : createSchema),
    defaultValues: {
      title: original?.title ?? '',
      description: original?.description ?? '',
      assignedToUserId: original?.assignedToUserId ?? '',
      priority: original?.priority ?? 'Medium',
      dueDate: toDateInput(original?.dueDate ?? null),
    },
  })

  const save = useMutation({
    mutationFn: (form: TaskForm) =>
      onSave(
        {
          ...form,
          description: form.description || null,
          assignedToUserId: form.assignedToUserId || null,
          dueDate: form.dueDate || null,
        },
        original?.updatedAt ?? '',
      ),
    onMutate: () => setMessage(null),
    onSuccess: onClose,
    onError: (error) => setMessage(showFieldErrors(error, fields, setError)),
  })

  const assignees = members.map(({ userId, name }) => ({ value: userId, label: name }))
  if (original?.assignedToUserId && !members.some((member) => member.userId === original.assignedToUserId)) {
    // Someone who left the project keeps their finished tasks.
    assignees.push({ value: original.assignedToUserId, label: original.assigneeName ?? 'Former member' })
  }

  const errors = formState.errors
  return (
    <Modal opened onClose={onClose} title={original ? 'Edit task' : 'New task'}>
      <form onSubmit={handleSubmit((form) => save.mutate(form))} noValidate>
        <Stack>
          {message && <ErrorMessage message={message} />}
          <TextInput label="Title" required data-autofocus error={errors.title?.message} {...register('title')} />
          <Textarea label="Description" autosize minRows={3} maxRows={10} error={errors.description?.message} {...register('description')} />
          <NativeSelect
            label="Assignee"
            data={[{ value: '', label: 'Unassigned' }, ...assignees]}
            error={errors.assignedToUserId?.message}
            {...register('assignedToUserId')}
          />
          <Group grow align="flex-start">
            <NativeSelect label="Priority" data={toOptions(priorityLabels)} error={errors.priority?.message} {...register('priority')} />
            <TextInput label="Due date" type="date" error={errors.dueDate?.message} {...register('dueDate')} />
          </Group>
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              Cancel
            </Button>
            <Button type="submit" loading={save.isPending}>
              {original ? 'Save' : 'Create task'}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
