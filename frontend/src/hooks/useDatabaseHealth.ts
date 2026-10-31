import { useEffect, useState } from 'react'
import { getDatabaseHealth } from '../services/healthService'

type State = 'loading' | 'healthy' | 'error'

export function useDatabaseHealth() {
  const [state, setState] = useState<State>('loading')
  const [message, setMessage] = useState('')

  useEffect(() => {
    let cancelled = false

    getDatabaseHealth()
      .then((result) => {
        if (cancelled) return
        setState('healthy')
        setMessage(result.status)
      })
      .catch((error: Error) => {
        if (cancelled) return
        setState('error')
        setMessage(error.message)
      })

    return () => {
      cancelled = true
    }
  }, [])

  return { state, message }
}
