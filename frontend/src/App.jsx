import { Suspense, lazy, useEffect } from 'react';
import { Routes, Route, Link, Navigate, useLocation } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext.jsx';
import { SettingsProvider, useSettings } from './context/SettingsContext.jsx';
import { ToastProvider } from './components/Toast/Toast.jsx';
import Navbar from './components/Navbar/Navbar.jsx';
import Footer from './components/Footer/Footer.jsx';
import OfflineBanner from './components/OfflineBanner/OfflineBanner.jsx';
import ErrorState from './components/ErrorState/ErrorState.jsx';
import LoadingScreen from './components/LoadingScreen/LoadingScreen.jsx';
import LanguageTransitionOverlay from './components/LanguageTransitionOverlay/LanguageTransitionOverlay.jsx';
import Home from './pages/Home/Home.jsx';
import Properties from './pages/Properties/Properties.jsx';
import PropertyDetails from './pages/PropertyDetails/PropertyDetails.jsx';
import Contact from './pages/Contact/Contact.jsx';
import Checkout from './pages/Checkout/Checkout.jsx';
import Favorites from './pages/Favorites/Favorites.jsx';
import Login from './pages/Login/Login.jsx';
import Register from './pages/Register/Register.jsx';
import ForgotPassword from './pages/ForgotPassword/ForgotPassword.jsx';
import ResetPassword from './pages/ResetPassword/ResetPassword.jsx';
import Profile from './pages/Profile/Profile.jsx';
import Sell from './pages/Sell/Sell.jsx';
import { ADMIN_LOGIN_PATH } from './config/adminConfig.js';
// AdminDashboard & AdminLogin are code-split: admin-only, rarely visited.
const AdminDashboard = lazy(() => import('./pages/AdminDashboard/AdminDashboard.jsx'));
const AdminLogin = lazy(() => import('./pages/AdminLogin/AdminLogin.jsx'));
import Privacy from './pages/Privacy/Privacy.jsx';
import Terms from './pages/Terms/Terms.jsx';
import Sitemap from './pages/Sitemap/Sitemap.jsx';
import WelcomeSelector from './pages/WelcomeSelector/WelcomeSelector.jsx';
import Compare from './pages/Compare/Compare.jsx';
import { CompareProvider } from './context/CompareContext.jsx';
import { PurposeProvider } from './context/PurposeContext.jsx';
import CompareFloatingBar from './components/CompareFloatingBar/CompareFloatingBar.jsx';
import WhatsAppButton from './components/WhatsAppButton/WhatsAppButton.jsx';

function ScrollToTop() {
  const { pathname, search } = useLocation();
  useEffect(() => {
    window.scrollTo({ top: 0, behavior: 'instant' });
  }, [pathname, search]);
  return null;
}

// Keyed by pathname so every route change plays the page-enter animation
// (search-param changes like filters don't remount — input focus is preserved).
function PageTransition({ children }) {
  const { pathname } = useLocation();
  return (
    <div key={pathname} className="page-enter">
      {children}
    </div>
  );
}

function ProtectedRoute({ children, roles }) {
  const { user, loading } = useAuth();
  const location = useLocation();
  if (loading) return null;
  if (!user) return <Navigate to="/login" state={{ from: location.pathname }} replace />;
  const currentRoles = user.roles?.length ? user.roles : [user.role];
  if (roles && !roles.some((role) => currentRoles.includes(role))) return <Navigate to="/" replace />;
  return children;
}

function GuestRoute({ children }) {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (user) return <Navigate to={(user.roles?.includes('Admin') || user.role === 'Admin') ? '/admin' : '/'} replace />;
  return children;
}

function AdminGuestRoute({ children }) {
  const { user, loading } = useAuth();
  if (!loading && (user?.roles?.includes('Admin') || user?.role === 'Admin')) {
    return <Navigate to="/admin" replace />;
  }
  return children;
}

function CustomerOnlyOrRedirectAdmin({ children }) {
  const { user, loading } = useAuth();
  if (!loading && (user?.roles?.includes('Admin') || user?.role === 'Admin')) {
    return <Navigate to="/admin" replace />;
  }
  return children;
}

function NotFound() {
  const { user } = useAuth();
  const isAdmin = user?.roles?.includes('Admin') || user?.role === 'Admin';
  return (
    <main className="container py-5">
      <ErrorState
        title="Page not found"
        error="The page you requested does not exist."
      />
      <div className="text-center">
        <Link to={isAdmin ? '/admin' : '/'} className="btn btn-brand">
          {isAdmin ? 'Back to Admin Dashboard' : 'Back to home'}
        </Link>
      </div>
    </main>
  );
}

function AppShell() {
  const location = useLocation();
  const { user, loading } = useAuth();
  const { isRtl } = useSettings();
  const isWelcome = location.pathname === '/welcome';
  const isAdminUser = !loading && (user?.roles?.includes('Admin') || user?.role === 'Admin');
  const isAdminRoute = location.pathname === '/admin' || location.pathname.startsWith('/admin/');
  const isAdminLoginRoute = location.pathname === ADMIN_LOGIN_PATH;
  const hasMode = typeof window !== 'undefined' && !!sessionStorage.getItem('darcom-mode-selected');

  // Admin landing is always /admin, never the public home/welcome selector.
  if (!hasMode && location.pathname === '/' && !isAdminUser) {
    if (loading) return null;
    return <Navigate to="/welcome" replace />;
  }

  // Dedicated Admin Login gate renders isolated from all public chrome.
  if (isAdminLoginRoute) {
    return (
      <>
        <LoadingScreen immediate />
        <OfflineBanner />
        <PageTransition>
          <Routes>
            <Route
              path={ADMIN_LOGIN_PATH}
              element={
                <AdminGuestRoute>
                  <Suspense fallback={null}>
                    <AdminLogin />
                  </Suspense>
                </AdminGuestRoute>
              }
            />
          </Routes>
        </PageTransition>
      </>
    );
  }

  // Render the immersive WelcomeSelector when on '/welcome' (unless signed in as Admin).
  if (isWelcome) {
    if (isAdminUser) return <Navigate to="/admin" replace />;
    return (
      <>
        <LoadingScreen />
        <WelcomeSelector />
      </>
    );
  }

  const hidePublicChrome = isAdminRoute || isAdminUser;

  return (
    <>
      <LoadingScreen />
      <LanguageTransitionOverlay />
      <ScrollToTop />
      <a href="#main-content" className="skip-link">
        Skip to main content
      </a>
      {!hidePublicChrome && <Navbar />}
      {isAdminUser && !isAdminRoute && (
        <div
          className="d-flex align-items-center justify-content-between px-3 py-2 text-white"
          style={{ background: '#0e2a33', borderBottom: '2px solid #c9a86a' }}
        >
          <span className="small fw-semibold">
            <i className="bi bi-shield-lock-fill me-2 text-warning" />
            {isRtl ? 'وضع المعاينة الإدارية للوحدة' : 'Administrative Property Preview'}
          </span>
          <Link to="/admin" className="btn btn-sm btn-outline-light">
            <i className={`bi ${isRtl ? 'bi-arrow-right' : 'bi-arrow-left'} me-1`} />
            {isRtl ? 'العودة للوحة الإدارة' : 'Back to Admin Dashboard'}
          </Link>
        </div>
      )}
      <OfflineBanner />
      <PageTransition>
        <Routes>
          <Route path="/" element={<CustomerOnlyOrRedirectAdmin><Home /></CustomerOnlyOrRedirectAdmin>} />
          <Route path="/properties" element={<CustomerOnlyOrRedirectAdmin><Properties /></CustomerOnlyOrRedirectAdmin>} />
          <Route path="/rent" element={<CustomerOnlyOrRedirectAdmin><Navigate to="/properties?purpose=rent" replace /></CustomerOnlyOrRedirectAdmin>} />
          <Route path="/welcome" element={<CustomerOnlyOrRedirectAdmin><WelcomeSelector /></CustomerOnlyOrRedirectAdmin>} />
          <Route path="/properties/:slug" element={<PropertyDetails />} />
          <Route path="/compare" element={<CustomerOnlyOrRedirectAdmin><Compare /></CustomerOnlyOrRedirectAdmin>} />
          <Route path="/contact" element={<CustomerOnlyOrRedirectAdmin><Contact /></CustomerOnlyOrRedirectAdmin>} />
          <Route
            path="/checkout/:slug"
            element={<ProtectedRoute><Checkout /></ProtectedRoute>}
          />
          <Route
            path="/favorites"
            element={<CustomerOnlyOrRedirectAdmin><ProtectedRoute><Favorites /></ProtectedRoute></CustomerOnlyOrRedirectAdmin>}
          />
          <Route
            path="/login"
            element={<GuestRoute><Login /></GuestRoute>}
          />
          <Route
            path="/register"
            element={<GuestRoute><Register /></GuestRoute>}
          />
          <Route
            path="/forgot-password"
            element={<GuestRoute><ForgotPassword /></GuestRoute>}
          />
          <Route
            path="/reset-password"
            element={<GuestRoute><ResetPassword /></GuestRoute>}
          />
          <Route path="/sell" element={<CustomerOnlyOrRedirectAdmin><Sell /></CustomerOnlyOrRedirectAdmin>} />
          <Route
            path="/profile"
            element={<ProtectedRoute><Profile /></ProtectedRoute>}
          />
          <Route
            path="/admin"
            element={<ProtectedRoute roles={['Admin']}><Suspense fallback={null}><AdminDashboard /></Suspense></ProtectedRoute>}
          />
          <Route path="/privacy" element={<Privacy />} />
          <Route path="/terms" element={<Terms />} />
          <Route path="/sitemap" element={<Sitemap />} />
          <Route path="*" element={<NotFound />} />
        </Routes>
      </PageTransition>
      {!hidePublicChrome && <CompareFloatingBar />}
      {!hidePublicChrome && <WhatsAppButton />}
      {!hidePublicChrome && <Footer />}
    </>
  );
}

export default function App() {
  return (
    <SettingsProvider>
      <PurposeProvider>
        <AuthProvider>
          <ToastProvider>
            <CompareProvider>
              <AppShell />
            </CompareProvider>
          </ToastProvider>
        </AuthProvider>
      </PurposeProvider>
    </SettingsProvider>
  );
}
