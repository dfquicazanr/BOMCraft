import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
import { ProtectedRoute } from './components/ProtectedRoute'
import { AuthProvider } from './context/AuthContext'
import { ConfigurationPage } from './pages/ConfigurationPage'
import { DashboardPage } from './pages/DashboardPage'
import { ForgotPasswordPage } from './pages/ForgotPasswordPage'
import { LoginPage } from './pages/LoginPage'
import { MachinesPage } from './pages/MachinesPage'
import { ManufacturedPartsPage } from './pages/ManufacturedPartsPage'
import { MaterialsPage } from './pages/MaterialsPage'
import { ProductDetailPage } from './pages/ProductDetailPage'
import { ProductsPage } from './pages/ProductsPage'
import { PurchasedPartsPage } from './pages/PurchasedPartsPage'
import { RegisterPage } from './pages/RegisterPage'
import { ResetPasswordPage } from './pages/ResetPasswordPage'
import { SettingsPage } from './pages/SettingsPage'
import { SubassembliesPage } from './pages/SubassembliesPage'
import { VariantManufacturingPage } from './pages/VariantManufacturingPage'

const qc = new QueryClient()

export default function App() {
  return (
    <QueryClientProvider client={qc}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />
            <Route path="/reset-password" element={<ResetPasswordPage />} />
            <Route
              element={
                <ProtectedRoute>
                  <Layout />
                </ProtectedRoute>
              }
            >
              <Route index element={<DashboardPage />} />
              <Route path="purchased-parts" element={<PurchasedPartsPage />} />
              <Route path="manufactured-parts" element={<ManufacturedPartsPage />} />
              <Route path="materials" element={<MaterialsPage />} />
              <Route path="products" element={<ProductsPage />} />
              <Route path="products/:id" element={<ProductDetailPage />} />
              <Route path="subassemblies" element={<SubassembliesPage />} />
              <Route path="machines" element={<MachinesPage />} />
              <Route path="settings" element={<SettingsPage />} />
              <Route path="configurations/:id" element={<ConfigurationPage />} />
              <Route path="variants/:variantId/manufacturing" element={<VariantManufacturingPage />} />
            </Route>
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  )
}
