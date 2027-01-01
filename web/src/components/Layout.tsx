import { AppShell, Burger, Button, Group, NavLink, Text } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { NavLink as RouterNavLink, Outlet } from 'react-router'
import type { UserRole } from '../api/types'
import { signOut } from '../auth/session'
import { useProfile } from '../auth/useProfile'

const roleNames: Record<UserRole, string> = {
  Administrator: 'Administrator',
  ProjectManager: 'Project manager',
  Employee: 'Employee',
}

/** Header and navigation around every page except sign-in. */
export function Layout() {
  const [menuOpened, menu] = useDisclosure()
  const profile = useProfile()

  return (
    <AppShell
      header={{ height: 56 }}
      navbar={{ width: 220, breakpoint: 'sm', collapsed: { mobile: !menuOpened } }}
      padding="md"
    >
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between" wrap="nowrap">
          <Group wrap="nowrap">
            <Burger opened={menuOpened} onClick={menu.toggle} hiddenFrom="sm" size="sm" aria-label="Menu" />
            <Text fw={700}>TeamFlow</Text>
          </Group>
          <Group wrap="nowrap">
            {profile && (
              <div>
                <Text size="sm">{profile.name}</Text>
                <Text size="xs" c="dimmed">
                  {roleNames[profile.role]}
                </Text>
              </div>
            )}
            <Button variant="default" size="xs" onClick={signOut}>
              Sign out
            </Button>
          </Group>
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        <NavLink component={RouterNavLink} to="/" end label="Dashboard" onClick={menu.close} />
      </AppShell.Navbar>
      <AppShell.Main>
        <Outlet />
      </AppShell.Main>
    </AppShell>
  )
}
