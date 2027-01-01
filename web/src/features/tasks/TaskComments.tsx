import { Button, Group, Paper, Stack, Text, Title } from '@mantine/core'
import { useState } from 'react'
import type { TaskComment, TaskDetails } from '../../api/types'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { formatDateTime } from '../../dates'
import { CommentForm } from './CommentForm'
import { useTaskActions } from './taskApi'

interface Props {
  task: TaskDetails
  canAdd: boolean
}

/** Epic 4. The API sends the comments oldest first, and says which ones this user can edit or delete. */
export function TaskComments({ task, canAdd }: Props) {
  const { addComment, updateComment, deleteComment } = useTaskActions()
  const [editingId, setEditingId] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<TaskComment | null>(null)

  return (
    <Paper withBorder p="md" component="section" aria-label="Comments">
      <Stack>
        <Title order={2} size="h4">
          Comments ({task.comments.length})
        </Title>
        {task.comments.length === 0 && <Text c="dimmed">No comments yet.</Text>}
        {task.comments.map((comment) => (
          <article key={comment.id} aria-label={`Comment by ${comment.authorName}`}>
            <Group gap="xs">
              <Text size="sm" fw={600}>
                {comment.authorName}
              </Text>
              <Text size="xs" c="dimmed">
                {formatDateTime(comment.createdAt)}
                {comment.updatedAt && ` (edited ${formatDateTime(comment.updatedAt)})`}
              </Text>
            </Group>
            {comment.canEdit && editingId === comment.id ? (
              <CommentForm
                label="Edit comment"
                submitLabel="Save"
                initialContent={comment.content}
                onSave={async (content) => {
                  await updateComment(comment.id, content)
                  setEditingId(null)
                }}
                onCancel={() => setEditingId(null)}
              />
            ) : (
              <>
                <Text size="sm" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>
                  {comment.content}
                </Text>
                <Group gap={0}>
                  {comment.canEdit && (
                    <Button size="compact-xs" variant="subtle" onClick={() => setEditingId(comment.id)}>
                      Edit
                    </Button>
                  )}
                  {comment.canDelete && (
                    <Button size="compact-xs" variant="subtle" color="red" onClick={() => setDeleting(comment)}>
                      Delete
                    </Button>
                  )}
                </Group>
              </>
            )}
          </article>
        ))}
        {canAdd && (
          <CommentForm label="Add a comment" submitLabel="Comment" onSave={(content) => addComment(task.id, content)} />
        )}
      </Stack>
      {deleting && (
        <ConfirmDialog
          title="Delete comment"
          message={`Delete this comment by ${deleting.authorName}? This cannot be undone.`}
          confirmLabel="Delete comment"
          onConfirm={() => deleteComment(deleting.id)}
          onClose={() => setDeleting(null)}
        />
      )}
    </Paper>
  )
}
