import { createContext, useContext } from 'react'
import type { NotificationUser } from '../types/notification'

export const NotificationContext = createContext<{
  user: NotificationUser
  unread: number
  refreshUnread: () => Promise<void>
} | null>(null)

export function useNotificationSession() {
  const value = useContext(NotificationContext)
  if (!value) throw new Error('NotificationSession is required')
  return value
}
