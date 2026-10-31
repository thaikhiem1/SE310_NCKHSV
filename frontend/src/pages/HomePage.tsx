import Loading from '../components/common/Loading'
import { useDatabaseHealth } from '../hooks/useDatabaseHealth'

export default function HomePage() {
  const { state, message } = useDatabaseHealth()

  return (
    <section className="space-y-4">
      <h1 className="text-3xl font-bold">NCKH Management</h1>
      <h2 className="text-xl font-semibold">Trạng thái kết nối</h2>
      {state === 'loading' && <Loading />}
      {state === 'healthy' && (
        <p className="rounded-md bg-green-100 px-4 py-3 text-green-800">
          Backend &amp; Database: {message}
        </p>
      )}
      {state === 'error' && (
        <p className="rounded-md bg-red-100 px-4 py-3 text-red-800">
          Không kết nối được backend: {message}
        </p>
      )}
    </section>
  )
}
