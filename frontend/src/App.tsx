import { BrowserRouter } from 'react-router-dom'
import AppRoutes from './routes/AppRoutes'
import AuthProvider from './components/AuthProvider'
import ToastViewport from './components/common/ToastViewport'

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
      <ToastViewport />
    </AuthProvider>
  )
}
