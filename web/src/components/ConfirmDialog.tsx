import { Button, Group, Modal, Stack, Text } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { ErrorMessage } from './ErrorMessage'

interface Props {
  title: string
  message: string
  confirmLabel: string
  /** The dialog closes when it succeeds. Otherwise it stays open and shows why. */
  onConfirm: () => Promise<unknown>
  onClose: () => void
}

/** Render it only while the question is asked. */
export function ConfirmDialog({ title, message, confirmLabel, onConfirm, onClose }: Props) {
  const confirm = useMutation({ mutationFn: onConfirm, onSuccess: onClose })

  return (
    <Modal opened onClose={onClose} title={title}>
      <Stack>
        <Text size="sm">{message}</Text>
        {confirm.isError && <ErrorMessage message={confirm.error.message} />}
        <Group justify="flex-end">
          <Button variant="default" onClick={onClose}>
            Cancel
          </Button>
          <Button color="red" loading={confirm.isPending} onClick={() => confirm.mutate()}>
            {confirmLabel}
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
