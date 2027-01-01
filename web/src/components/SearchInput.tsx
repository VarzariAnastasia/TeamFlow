import { TextInput } from '@mantine/core'
import { useDebouncedCallback } from '@mantine/hooks'
import { useEffect, useRef, useState } from 'react'

interface Props {
  label: string
  value: string
  onChange: (value: string) => void
}

/** Reports the text once the user pauses typing, so that not every key press is a request. */
export function SearchInput({ label, value, onChange }: Props) {
  const [text, setText] = useState(value)
  const reported = useRef(value)

  const report = useDebouncedCallback((next: string) => {
    reported.current = next.trim()
    onChange(reported.current)
  }, 300)

  // Follow changes from elsewhere, such as the back button, but never undo what is being typed.
  useEffect(() => {
    if (value !== reported.current) {
      reported.current = value
      setText(value)
    }
  }, [value])

  return (
    <TextInput
      label={label}
      type="search"
      value={text}
      onChange={(event) => {
        setText(event.currentTarget.value)
        report(event.currentTarget.value)
      }}
    />
  )
}
