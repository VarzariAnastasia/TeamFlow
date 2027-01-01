import { Group, Pagination, Stack, Table, Text, UnstyledButton } from '@mantine/core'
import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import type { Paged } from '../api/types'
import { ErrorMessage } from './ErrorMessage'
import { LoadingSpinner } from './LoadingSpinner'
import type { Sort } from './useListParams'

export interface Column<T> {
  header: string
  render: (item: T) => ReactNode
  /** The API name of the field. Without it, the column cannot be sorted. */
  sortField?: string
}

interface Props<T> {
  /** Names the table for screen readers. */
  label: string
  query: UseQueryResult<Paged<T>, Error>
  columns: Column<T>[]
  emptyMessage: string
  page: number
  onPageChange: (page: number) => void
  sort?: Sort
  onSortChange?: (sort: Sort) => void
}

/** One page of a list from the API, with its loading, error and empty states (AC-UI-1, AC-UI-2). */
export function DataTable<T extends { id: string }>(props: Props<T>) {
  const { label, query, columns, emptyMessage, page, onPageChange, sort, onSortChange } = props

  if (query.isError) {
    return <ErrorMessage message={query.error.message} onRetry={() => void query.refetch()} />
  }
  if (!query.data) {
    return <LoadingSpinner />
  }

  const { items, totalCount, pageSize } = query.data
  const totalPages = Math.ceil(totalCount / pageSize)

  return (
    <Stack>
      {items.length === 0 ? (
        <Text c="dimmed">{totalCount === 0 ? emptyMessage : 'This page is empty. Choose another one.'}</Text>
      ) : (
        <Table.ScrollContainer minWidth={600}>
          {/* The previous page stays visible, but dimmed, while the next one loads. */}
          <Table aria-label={label} aria-busy={query.isPlaceholderData} opacity={query.isPlaceholderData ? 0.5 : 1} highlightOnHover>
            <Table.Thead>
              <Table.Tr>
                {columns.map(({ header, sortField }) => {
                  if (!sortField || !onSortChange) {
                    return <Table.Th key={header}>{header}</Table.Th>
                  }
                  const active = sort?.field === sortField
                  return (
                    <Table.Th
                      key={header}
                      aria-sort={active ? (sort.descending ? 'descending' : 'ascending') : 'none'}
                    >
                      <UnstyledButton
                        fz="sm"
                        fw={700}
                        onClick={() => onSortChange({ field: sortField, descending: active && !sort.descending })}
                      >
                        {header}
                        <span aria-hidden> {active ? (sort.descending ? '↓' : '↑') : '↕'}</span>
                      </UnstyledButton>
                    </Table.Th>
                  )
                })}
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {items.map((item) => (
                <Table.Tr key={item.id}>
                  {columns.map(({ header, render }) => (
                    <Table.Td key={header}>{render(item)}</Table.Td>
                  ))}
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      )}
      {totalCount > 0 && (
        <Group justify="space-between">
          <Text size="sm" c="dimmed">
            {totalCount} in total
          </Text>
          {(totalPages > 1 || page > totalPages) && (
            <Pagination
              total={totalPages}
              value={page}
              onChange={onPageChange}
              getControlProps={(control) => ({ 'aria-label': `${control} page` })}
            />
          )}
        </Group>
      )}
    </Stack>
  )
}
