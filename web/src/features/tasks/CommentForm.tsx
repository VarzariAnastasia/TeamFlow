import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Group, Stack, Textarea } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { showFieldErrors } from '../../api/formErrors'
import { ErrorMessage } from '../../components/ErrorMessage'

// BR-C1
const schema = z.object({
  content: z.string().trim().min(1, 'Comment is required').max(2000, 'Comment cannot exceed 2000 characters'),
})

interface Props {
  label: string
  submitLabel: string
  initialContent?: string
  onSave: (content: string) => Promise<unknown>
  onCancel?: () => void
}

/** Writes a new comment or edits one. It is empty again after saving. */
export function CommentForm({ label, submitLabel, initialContent = '', onSave, onCancel }: Props) {
  const [message, setMessage] = useState<string | null>(null)
  const { register, handleSubmit, setError, reset, formState } = useForm<z.infer<typeof schema>>({
    resolver: zodResolver(schema),
    defaultValues: { content: initialContent },
  })

  const save = useMutation({
    mutationFn: ({ content }: z.infer<typeof schema>) => onSave(content),
    onMutate: () => setMessage(null),
    onSuccess: () => reset({ content: '' }),
    onError: (error) => setMessage(showFieldErrors(error, ['content'], setError)),
  })

  return (
    <form onSubmit={handleSubmit((form) => save.mutate(form))} noValidate>
      <Stack gap="xs">
        {message && <ErrorMessage message={message} />}
        <Textarea label={label} autosize minRows={2} maxRows={10} error={formState.errors.content?.message} {...register('content')} />
        <Group>
          <Button type="submit" size="xs" loading={save.isPending}>
            {submitLabel}
          </Button>
          {onCancel && (
            <Button size="xs" variant="default" onClick={onCancel}>
              Cancel
            </Button>
          )}
        </Group>
      </Stack>
    </form>
  )
}
