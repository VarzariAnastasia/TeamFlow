import { useSearchParams } from 'react-router'

export interface Sort {
  field: string
  descending: boolean
}

/** Filters, sorting and page number of a list, stored in the URL (AC-UI-6). */
export function useListParams() {
  const [params, setParams] = useSearchParams()

  const change = (name: string, value: string | null, replace: boolean) =>
    setParams(
      (previous) => {
        const next = new URLSearchParams(previous)
        // Another filter or order gives another list, so start at its first page.
        next.delete('page')
        if (value) {
          next.set(name, value)
        } else {
          next.delete(name)
        }
        return next
      },
      { replace },
    )

  const sort = params.get('sort')
  return {
    get: (name: string) => params.get(name),
    set: (name: string, value: string | null) => change(name, value, true),
    page: Math.max(1, Number.parseInt(params.get('page') ?? '', 10) || 1),
    setPage: (page: number) => change('page', page > 1 ? String(page) : null, false),
    /** Written as "title", or "-title" for descending. */
    sort: sort ? { field: sort.replace(/^-/, ''), descending: sort.startsWith('-') } : undefined,
    setSort: ({ field, descending }: Sort) => change('sort', descending ? `-${field}` : field, true),
  }
}
