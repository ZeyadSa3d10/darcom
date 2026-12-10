import { useCallback, useEffect, useRef, useState } from 'react';
import LoadingSkeleton from '../../../components/LoadingSkeleton/LoadingSkeleton.jsx';
import EmptyState from '../../../components/EmptyState/EmptyState.jsx';
import ErrorState from '../../../components/ErrorState/ErrorState.jsx';
import Pagination from '../../../components/Pagination/Pagination.jsx';
import Modal from '../../../components/Modal/Modal.jsx';
import { useToast } from '../../../components/Toast/Toast.jsx';
import { useSettings } from '../../../context/SettingsContext.jsx';
import { adminService } from '../../../services/adminService.js';
import AdminPropertyDetailsModal from './AdminPropertyDetailsModal.jsx';
import './RequestsManager.css';

const STATUSES = ['', 'Pending', 'UnderReview', 'Contacted', 'Negotiation', 'Approved', 'Rejected', 'Completed', 'Cancelled'];

const ALLOWED_TRANSITIONS = {
  Pending: ['UnderReview', 'Contacted', 'Cancelled'],
  UnderReview: ['Contacted', 'Negotiation', 'Approved', 'Rejected', 'Cancelled'],
  Contacted: ['Negotiation', 'Approved', 'Rejected', 'Cancelled'],
  Negotiation: ['Approved', 'Rejected', 'Cancelled'],
  Approved: ['Completed', 'Cancelled'],
  Rejected: [],
  Completed: [],
  Cancelled: [],
};

function toWhatsAppUrl(phone) {
  if (!phone) return null;
  const digits = phone.replace(/\D/g, '');
  if (digits.length < 8) return null;
  const normalized = digits.startsWith('01') ? `2${digits}` : digits;
  return `https://wa.me/${normalized}`;
}

function formatStatusClass(st) {
  const s = (st || '').toLowerCase();
  if (s === 'pending') return 'rm-status-pending';
  if (s === 'underreview' || s === 'contacted' || s === 'negotiation') return 'rm-status-progress';
  if (s === 'approved' || s === 'completed') return 'rm-status-done';
  if (s === 'rejected' || s === 'cancelled') return 'rm-status-rejected';
  return '';
}

// kind: 'purchase' | 'booking'
export default function RequestsManager({ kind, onChanged, refreshTrigger = 0 }) {
  const { t, isRtl } = useSettings();
  const toast = useToast();
  const isPurchase = kind === 'purchase';

  const [status, setStatus] = useState('');
  const [items, setItems] = useState([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [total, setTotal] = useState(0);
  const [state, setState] = useState('loading');

  const [selected, setSelected] = useState(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [nextStatus, setNextStatus] = useState('');
  const [notes, setNotes] = useState('');
  const [modalError, setModalError] = useState('');
  const [busy, setBusy] = useState(false);
  const [availability, setAvailability] = useState(null);
  const [confirmationSelection, setConfirmationSelection] = useState(null);
  const [availabilityLoading, setAvailabilityLoading] = useState(false);
  const [availabilityError, setAvailabilityError] = useState('');
  const [nearestDates, setNearestDates] = useState([]);
  const [nearestDatesOpen, setNearestDatesOpen] = useState(false);
  const [nearestDatesLoading, setNearestDatesLoading] = useState(false);
  const [nearestDatesError, setNearestDatesError] = useState('');
  const [alternativeSearchOpen, setAlternativeSearchOpen] = useState(false);
  const [alternativeFilters, setAlternativeFilters] = useState({ villageId: '', propertyTypeId: '', bedrooms: '' });
  const [villages, setVillages] = useState([]);
  const [propertyTypes, setPropertyTypes] = useState([]);
  const [alternativeResults, setAlternativeResults] = useState([]);
  const [alternativePage, setAlternativePage] = useState(1);
  const [alternativeTotalPages, setAlternativeTotalPages] = useState(1);
  const [alternativeLoading, setAlternativeLoading] = useState(false);
  const [alternativeError, setAlternativeError] = useState('');
  const restoredAlternativeRequest = useRef(false);

  const [viewPropertyId, setViewPropertyId] = useState(null);

  const getStatusLabel = (st) => {
    if (!st) return isRtl ? 'كافة الحالات' : 'All statuses';
    const map = {
      Pending: isRtl ? 'قيد الانتظار' : 'Pending',
      UnderReview: isRtl ? 'قيد المراجعة' : 'Under Review',
      Contacted: isRtl ? 'تم التواصل' : 'Contacted',
      Negotiation: isRtl ? 'قيد التفاوض' : 'Negotiation',
      Approved: isRtl ? 'تمت الموافقة' : 'Approved',
      Rejected: isRtl ? 'مرفوض' : 'Rejected',
      Completed: isRtl ? 'مكتمل بنجاح' : 'Completed',
      Cancelled: isRtl ? 'ملغي' : 'Cancelled',
    };
    return map[st] || st;
  };

  const getPurposeLabel = (purpose) => {
    if (!purpose) return '—';
    if (purpose === 'Rent') return isRtl ? 'للإيجار' : 'For Rent';
    if (purpose === 'Sale') return isRtl ? 'للبيع' : 'For Sale';
    return purpose;
  };

  const load = useCallback(
    async (p = 1, st = '') => {
      setState('loading');
      try {
        const fn = isPurchase ? adminService.purchaseRequests : adminService.bookingRequests;
        const res = await fn(st ? { status: st, page: p, pageSize: 12 } : { page: p, pageSize: 12 });
        setItems(res.data?.data ?? []);
        setTotal(res.data?.totalCount ?? 0);
        setTotalPages(res.data?.totalPages ?? 1);
        setPage(res.data?.page ?? p);
        setState('done');
      } catch {
        setState('error');
      }
    },
    [isPurchase]
  );

  useEffect(() => {
    setStatus('');
    load(1, '');
  }, [load, kind]);

  useEffect(() => {
    if (refreshTrigger > 0) load(page, status);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [refreshTrigger]);

  const openRow = async (row) => {
    const queryRequestId = new URLSearchParams(window.location.search).get('rentalRequestId');
    if (queryRequestId && Number(queryRequestId) !== row.id) clearAlternativeContext();
    setSelected(row);
    setNextStatus('');
    setNotes(row.adminNotes || '');
    setModalError('');
    setAvailability(null);
    setConfirmationSelection(null);
    setAvailabilityError('');
    setNearestDates([]);
    setNearestDatesOpen(false);
    setNearestDatesError('');
    setAlternativeSearchOpen(false);
    setAlternativeResults([]);
    setDetailLoading(true);
    try {
      const fn = isPurchase ? adminService.purchaseRequestById : adminService.bookingRequestById;
      const res = await fn(row.id);
      if (res?.data) {
        setSelected(res.data);
        setNotes(res.data.adminNotes || '');
        if (kind === 'booking') {
          setAlternativeFilters({
            villageId: res.data.property?.villageId ? String(res.data.property.villageId) : '',
            propertyTypeId: res.data.property?.propertyTypeId ? String(res.data.property.propertyTypeId) : '',
            bedrooms: res.data.property?.bedrooms != null ? String(res.data.property.bedrooms) : '',
          });
        }
      }
    } catch {
      // Keep list row snapshot gracefully if background detail fetch fails
    } finally {
      setDetailLoading(false);
    }
  };

  const applyStatus = async () => {
    if (!selected || !nextStatus || busy) return;
    if (!isPurchase && nextStatus === 'Approved' && !availability?.isAvailable && !confirmationSelection) {
      const message = availability?.conflict
        ? 'The requested dates conflict with a confirmed booking. Search for an alternative or recheck availability.'
        : 'Run Check Availability before confirming this rental request.';
      setModalError(message);
      return;
    }
    setBusy(true);
    setModalError('');
    try {
      const payload = {
        status: nextStatus,
        adminNotes: notes.trim() || null,
      };
      if (isPurchase) {
        await adminService.setPurchaseStatus(selected.id, payload);
      } else {
        if (nextStatus === 'Approved' && confirmationSelection) {
          payload.confirmedPropertyId = confirmationSelection.propertyId;
          payload.confirmedStartDate = confirmationSelection.startDate;
          payload.confirmedEndDate = confirmationSelection.endDate;
        }
        await adminService.setBookingStatus(selected.id, payload);
      }
      toast.success(
        isRtl
          ? `تم تحديث حالة المعاملة إلى (${getStatusLabel(nextStatus)}) وإشعار العميل.`
          : `Request moved to ${getStatusLabel(nextStatus)}. Customer notified.`
      );
      clearAlternativeContext();
      setSelected(null);
      load(page, status);
      onChanged?.();
    } catch (e) {
      const msg =
        e?.message ||
        e?.errors?.[0]?.message ||
        (isRtl ? 'تعذر تحديث حالة المعاملة. يرجى المحاولة مرة أخرى.' : 'Status update failed.');
      setModalError(msg);
      toast.error(msg);
    } finally {
      setBusy(false);
    }
  };

  const loadAlternativeRentals = async (id, filters = alternativeFilters, nextPage = 1) => {
    setAlternativeLoading(true);
    setAlternativeError('');
    try {
      const contextUrl = new URL(window.location.href);
      contextUrl.searchParams.set('rentalRequestId', String(id));
      contextUrl.searchParams.set('rentalAlternatives', '1');
      contextUrl.searchParams.set('rentalVillageId', filters.villageId || '');
      contextUrl.searchParams.set('rentalPropertyTypeId', filters.propertyTypeId || '');
      contextUrl.searchParams.set('rentalBedrooms', filters.bedrooms || '');
      contextUrl.searchParams.set('rentalPage', String(nextPage));
      window.history.replaceState(window.history.state, '', contextUrl);
      const params = { page: nextPage, pageSize: 8 };
      if (filters.villageId) params.villageId = Number(filters.villageId);
      if (filters.propertyTypeId) params.propertyTypeId = Number(filters.propertyTypeId);
      if (filters.bedrooms) params.bedrooms = Number(filters.bedrooms);
      const result = await adminService.availableRentalAlternatives(id, params);
      setAlternativeResults(result.data?.data ?? []);
      setAlternativePage(result.data?.page ?? nextPage);
      setAlternativeTotalPages(result.data?.totalPages ?? 1);
    } catch (error) {
      setAlternativeError(error?.message || 'Could not load available chalets.');
      setAlternativeResults([]);
    } finally {
      setAlternativeLoading(false);
    }
  };

  const checkAvailability = async () => {
    if (!selected || isPurchase) return;
    setAvailabilityLoading(true);
    setAvailabilityError('');
    setAvailability(null);
    setConfirmationSelection(null);
    setNearestDates([]);
    setNearestDatesOpen(false);
    setNearestDatesError('');
    try {
      const result = await adminService.checkRentalAvailability(selected.id);
      setAvailability(result.data);
    } catch (error) {
      setAvailabilityError(error?.message || 'Could not check availability.');
    } finally {
      setAvailabilityLoading(false);
    }
  };

  const findNearestDates = async () => {
    if (!selected || !availability?.conflict) return;
    setNearestDatesLoading(true);
    setNearestDatesError('');
    setNearestDatesOpen(true);
    try {
      const result = await adminService.nearestAvailableRentalDates(selected.id);
      setNearestDates(result.data ?? []);
    } catch (error) {
      setNearestDatesError(error?.message || 'Could not find available dates.');
      setNearestDates([]);
    } finally {
      setNearestDatesLoading(false);
    }
  };

  const openAlternativeSearch = async () => {
    if (!selected || isPurchase) return;
    const defaults = {
      villageId: selected.property?.villageId ? String(selected.property.villageId) : '',
      propertyTypeId: selected.property?.propertyTypeId ? String(selected.property.propertyTypeId) : '',
      bedrooms: selected.property?.bedrooms != null ? String(selected.property.bedrooms) : '',
    };
    setAlternativeFilters(defaults);
    setAlternativeSearchOpen(true);
    if (!villages.length) {
      const [villageRows, typeRows] = await Promise.all([
        adminService.rentalVillages().catch(() => []),
        adminService.rentalPropertyTypes().catch(() => []),
      ]);
      setVillages(villageRows);
      setPropertyTypes(typeRows);
    }
    await loadAlternativeRentals(selected.id, defaults, 1);
  };

  const clearAlternativeContext = () => {
    const contextUrl = new URL(window.location.href);
    ['rentalRequestId', 'rentalAlternatives', 'rentalVillageId', 'rentalPropertyTypeId', 'rentalBedrooms', 'rentalPage']
      .forEach((key) => contextUrl.searchParams.delete(key));
    window.history.replaceState(window.history.state, '', contextUrl);
  };

  const prepareWhatsAppDraft = (message) => {
    const whatsappUrl = selected ? toWhatsAppUrl(selected.whatsAppNumber || selected.phone) : null;
    if (!whatsappUrl) {
      toast.error('The customer does not have a valid WhatsApp number.');
      return;
    }
    window.open(`${whatsappUrl}?text=${encodeURIComponent(message)}`, '_blank', 'noopener,noreferrer');
  };

  const prepareDateDraft = (range) => {
    if (!selected || !range) return;
    const start = new Date(range.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US');
    const end = new Date(range.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US');
    const nights = Math.max(0, Math.round((new Date(range.endDate) - new Date(range.startDate)) / 86400000));
    const message = isRtl
      ? `مرحبًا ${selected.fullName}، بخصوص طلب الإيجار ${selected.requestNumber}، الشاليه متاح من ${start} إلى ${end} (${nights} ليالٍ).`
      : `Hello ${selected.fullName}, regarding rental request ${selected.requestNumber}, the chalet is available from ${start} to ${end} (${nights} nights).`;
    prepareWhatsAppDraft(message);
  };

  const preparePropertyDraft = (property) => {
    if (!selected || !property) return;
    const start = new Date(selected.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US');
    const end = new Date(selected.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US');
    const message = isRtl
      ? `مرحبًا ${selected.fullName}، بخصوص طلب الإيجار ${selected.requestNumber} (${start} إلى ${end})، قد يناسبك هذا الشاليه البديل: ${property.title}، ${property.villageName}، ${property.propertyType}، ${property.bedrooms ?? 'غير محدد'} غرف نوم، بسعر ${Number(property.price).toLocaleString()} ${property.currency}.`
      : `Hello ${selected.fullName}, regarding rental request ${selected.requestNumber} (${start} to ${end}), this chalet may be a suitable alternative: ${property.title}, ${property.villageName}, ${property.propertyType}, ${property.bedrooms ?? 'N/A'} bedrooms, ${Number(property.price).toLocaleString()} ${property.currency}.`;
    prepareWhatsAppDraft(message);
  };

  const selectDateForConfirmation = (range) => {
    if (!selected?.property || !range) return;
    setConfirmationSelection({
      propertyId: selected.property.id,
      propertyTitle: selected.property.title,
      startDate: range.startDate,
      endDate: range.endDate,
    });
    setModalError('');
  };

  const selectPropertyForConfirmation = (property) => {
    if (!selected || !property) return;
    setConfirmationSelection({
      propertyId: property.id,
      propertyTitle: property.title,
      startDate: selected.startDate,
      endDate: selected.endDate,
    });
    setModalError('');
  };

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const requestId = Number(params.get('rentalRequestId'));
    if (kind !== 'booking' || !requestId || !items.length || selected || restoredAlternativeRequest.current)
      return;
    const row = items.find((item) => item.id === requestId);
    if (row) {
      restoredAlternativeRequest.current = true;
      openRow(row);
    }
  }, [items, kind, selected]);

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    if (kind !== 'booking' || !selected || detailLoading
      || Number(params.get('rentalRequestId')) !== selected.id
      || params.get('rentalAlternatives') !== '1') return;

    const defaults = {
      villageId: params.has('rentalVillageId') ? params.get('rentalVillageId') : (selected.property?.villageId ? String(selected.property.villageId) : ''),
      propertyTypeId: params.has('rentalPropertyTypeId') ? params.get('rentalPropertyTypeId') : (selected.property?.propertyTypeId ? String(selected.property.propertyTypeId) : ''),
      bedrooms: params.has('rentalBedrooms') ? params.get('rentalBedrooms') : (selected.property?.bedrooms != null ? String(selected.property.bedrooms) : ''),
    };
    setAlternativeFilters(defaults);
    setAlternativeSearchOpen(true);
    const pageFromUrl = Math.max(1, Number(params.get('rentalPage')) || 1);
    if (!villages.length) {
      Promise.all([adminService.rentalVillages().catch(() => []), adminService.rentalPropertyTypes().catch(() => [])])
        .then(([villageRows, typeRows]) => { setVillages(villageRows); setPropertyTypes(typeRows); });
    }
    loadAlternativeRentals(selected.id, defaults, pageFromUrl);
  }, [selected, detailLoading, kind]);

  const allowedNextStatuses = selected ? ALLOWED_TRANSITIONS[selected.status] || [] : [];
  const selectedWaUrl = selected ? toWhatsAppUrl(selected.whatsAppNumber || selected.phone) : null;

  return (
    <div>
      <div className="admin-toolbar">
        <select
          value={status}
          onChange={(e) => {
            setStatus(e.target.value);
            load(1, e.target.value);
          }}
          aria-label="Filter by status"
        >
          {STATUSES.map((s) => (
            <option key={s} value={s}>
              {getStatusLabel(s)}
            </option>
          ))}
        </select>
        {status && (
          <button
            type="button"
            className="btn btn-outline-secondary btn-sm"
            onClick={() => {
              setStatus('');
              load(1, '');
            }}
          >
            <i className="bi bi-x-circle me-1" />
            {isRtl ? 'إلغاء الفلتر' : 'Clear Filter'}
          </button>
        )}
      </div>

      {state === 'loading' && <LoadingSkeleton count={4} />}
      {state === 'error' && (
        <ErrorState
          error={isRtl ? 'تعذر تحميل قائمة الطلبات.' : 'Could not load requests.'}
          onRetry={() => load(page, status)}
        />
      )}
      {state === 'done' && total === 0 && (
        <EmptyState
          icon="bi-inbox"
          title={isRtl ? 'لا توجد طلبات مسجلة' : 'No requests.'}
          message={isRtl ? 'ستظهر هنا كافة طلبات العملاء الجديدة فور وصولها.' : 'New customer requests appear here.'}
        />
      )}
      {state === 'done' && total > 0 && (
        <>
          <p className="text-meta">
            {total} {isRtl ? 'معاملة مسجلة' : 'requests'}
          </p>
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead>
                <tr>
                  <th>{t('admin.table.number', isRtl ? 'رقم المعاملة' : 'Request #')}</th>
                  <th>{t('admin.table.property', isRtl ? 'العقار' : 'Property')}</th>
                  <th>{t('admin.table.customer', isRtl ? 'العميل' : 'Customer')}</th>
                  <th>{t('admin.table.status', isRtl ? 'الحالة' : 'Status')}</th>
                  <th>{t('admin.table.date', isRtl ? 'التاريخ' : 'Date')}</th>
                  <th>{t('admin.table.actions', isRtl ? 'الإجراءات' : 'Actions')}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((r) => (
                  <tr key={r.id}>
                    <td>
                      <strong className="font-monospace" dir="ltr">
                        {r.requestNumber}
                      </strong>
                    </td>
                    <td className="wrap-cell">
                      <div className="d-flex flex-column gap-1">
                        <div className="d-flex align-items-center gap-2 flex-wrap">
                          <button
                            type="button"
                            className="rm-prop-id-btn"
                            onClick={() => setViewPropertyId(r.property?.id)}
                            title={isRtl ? 'عرض تفاصيل العقار والمالك' : 'View property & owner details'}
                          >
                            #{r.property?.id}
                          </button>
                          <span className="fw-semibold">{r.property?.title}</span>
                        </div>
                        <small className="text-meta">
                          {r.property?.villageName || r.property?.location}
                          {r.property?.zoneName ? ` · ${r.property.zoneName}` : ''}
                        </small>
                      </div>
                    </td>
                    <td>
                      <strong>{r.fullName}</strong>
                      <br />
                      <span className="text-meta" dir="ltr">
                        {r.phone}
                      </span>
                    </td>
                    <td>
                      <span className={`badge-status ${formatStatusClass(r.status)}`}>
                        {getStatusLabel(r.status)}
                      </span>
                    </td>
                    <td className="text-meta">
                      {new Date(r.createdAt).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn-outline-secondary btn-sm"
                        onClick={() => openRow(r)}
                      >
                        <i className="bi bi-pencil-square me-1"></i>
                        <span>{isRtl ? 'مراجعة وتعديل' : 'Review'}</span>
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} totalPages={totalPages} onChange={(n) => load(n, status)} />
        </>
      )}

      {selected && (
        <Modal
          size="xl"
          title={
            isRtl
              ? `${isPurchase ? 'مراجعة طلب الشراء' : 'مراجعة طلب الإيجار'} · ${selected.requestNumber}`
              : `${isPurchase ? 'Purchase Request Review' : 'Rental Request Review'} · ${selected.requestNumber}`
          }
          onClose={() => { clearAlternativeContext(); setSelected(null); }}
        >
          <div className="rm-modal-wrap">
            {/* A. Request Header Banner */}
            <div className="rm-header-card">
              <div className="rm-header-meta">
                <span className="rm-req-num" dir="ltr">
                  {selected.requestNumber}
                </span>
                <span className={`badge-status ${formatStatusClass(selected.status)}`}>
                  {getStatusLabel(selected.status)}
                </span>
                <span className="rm-kind-pill">
                  <i className={`bi ${isPurchase ? 'bi-bag-check' : 'bi-key'} me-1`} />
                  {isPurchase ? (isRtl ? 'طلب شراء' : 'Purchase Request') : isRtl ? 'طلب إيجار' : 'Rental Request'}
                </span>
              </div>
              <div className="rm-created-date">
                <i className="bi bi-calendar3 me-1" />
                <span>
                  {new Date(selected.createdAt).toLocaleString(isRtl ? 'ar-EG' : 'en-US', {
                    dateStyle: 'medium',
                    timeStyle: 'short',
                  })}
                </span>
              </div>
            </div>

            {detailLoading && (
              <div className="rm-loading-strip">
                <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true" />
                <span>{isRtl ? 'جارٍ تحميل أحدث التفاصيل…' : 'Syncing full request details…'}</span>
              </div>
            )}

            {/* Main 2-Column CRM Grid */}
            <div className="rm-crm-grid">
              {/* Left Column: Property + Customer */}
              <div className="rm-col">
                {/* B. Requested Property Card */}
                <section className="rm-card">
                  <div className="rm-card-head">
                    <h4>
                      <i className="bi bi-house-door-fill me-2" />
                      {isRtl ? 'العقار المطلوب' : 'Requested Property'}
                    </h4>
                    <button
                      type="button"
                      className="rm-prop-id-btn"
                      onClick={() => setViewPropertyId(selected.property?.id)}
                      title={isRtl ? 'فتح تفاصيل العقار وبيانات المالك' : 'Open property & owner details'}
                    >
                      <i className="bi bi-box-arrow-up-right me-1" />
                      {isRtl ? `عقار #${selected.property?.id}` : `Property #${selected.property?.id}`}
                    </button>
                  </div>

                  <div className="rm-prop-summary">
                    <img
                      src={selected.property?.primaryImageUrl || '/images/property-fallback.svg'}
                      alt={selected.property?.title || 'Property'}
                      className="rm-prop-thumb"
                      onError={(e) => {
                        e.currentTarget.src = '/images/property-fallback.svg';
                      }}
                    />
                    <div className="rm-prop-info">
                      <h5 className="rm-prop-title">{selected.property?.title}</h5>
                      <div className="rm-prop-badges">
                        {selected.property?.referenceNumber && (
                          <span className="rm-mini-tag" dir="ltr">
                            {selected.property.referenceNumber}
                          </span>
                        )}
                        {selected.property?.purpose && (
                          <span className="rm-mini-tag rm-tag-purpose">
                            {getPurposeLabel(selected.property.purpose)}
                          </span>
                        )}
                        {selected.property?.propertyType && (
                          <span className="rm-mini-tag">{selected.property.propertyType}</span>
                        )}
                      </div>
                      <div className="rm-prop-price" dir="ltr">
                        {Number(selected.property?.price || 0).toLocaleString('en-US')}{' '}
                        {selected.property?.currency || t('common.egp', 'EGP')}
                      </div>
                    </div>
                  </div>

                  <dl className="rm-dl mt-3">
                    <div>
                      <dt>{isRtl ? 'رقم العقار المرجعي (ID)' : 'Property ID'}</dt>
                      <dd>
                        <button
                          type="button"
                          className="btn btn-link btn-sm p-0 rm-id-link"
                          onClick={() => setViewPropertyId(selected.property?.id)}
                        >
                          #{selected.property?.id} ({isRtl ? 'عرض العقار والمالك' : 'View Property & Owner'})
                        </button>
                      </dd>
                    </div>
                    <div>
                      <dt>{isRtl ? 'القرية / الموقع' : 'Village / Location'}</dt>
                      <dd>{selected.property?.villageName || selected.property?.location || '—'}</dd>
                    </div>
                    {selected.property?.zoneName && (
                      <div>
                        <dt>{isRtl ? 'المنطقة' : 'Zone'}</dt>
                        <dd>{selected.property.zoneName}</dd>
                      </div>
                    )}
                    {selected.property?.status && (
                      <div>
                        <dt>{isRtl ? 'حالة العقار الحالية' : 'Property Status'}</dt>
                        <dd>{selected.property.status}</dd>
                      </div>
                    )}
                  </dl>
                </section>

                {/* C. Customer Information Card */}
                <section className="rm-card">
                  <div className="rm-card-head">
                    <h4>
                      <i className="bi bi-person-vcard-fill me-2" />
                      {isRtl ? 'بيانات العميل' : 'Customer Information'}
                    </h4>
                  </div>

                  <dl className="rm-dl">
                    <div>
                      <dt>{isRtl ? 'الاسم الكامل' : 'Full Name'}</dt>
                      <dd className="fw-bold">{selected.fullName}</dd>
                    </div>
                    <div>
                      <dt>{isRtl ? 'رقم الهاتف' : 'Phone Number'}</dt>
                      <dd dir="ltr" className="rm-ltr-val">{selected.phone}</dd>
                    </div>
                    {selected.whatsAppNumber && (
                      <div>
                        <dt>{isRtl ? 'رقم الواتساب' : 'WhatsApp Number'}</dt>
                        <dd dir="ltr" className="rm-ltr-val">{selected.whatsAppNumber}</dd>
                      </div>
                    )}
                    <div className="rm-dl-full">
                      <dt>{isRtl ? 'البريد الإلكتروني' : 'Email Address'}</dt>
                      <dd dir="ltr" className="rm-wrap-val">
                        <a href={`mailto:${selected.email}`}>{selected.email}</a>
                      </dd>
                    </div>
                    {(selected.city || selected.country) && (
                      <div>
                        <dt>{isRtl ? 'المدينة / الدولة' : 'City / Country'}</dt>
                        <dd>{[selected.city, selected.country].filter(Boolean).join(', ')}</dd>
                      </div>
                    )}
                    {selected.preferredContact && (
                      <div>
                        <dt>{isRtl ? 'وسيلة التواصل المفضلة' : 'Preferred Contact'}</dt>
                        <dd>{selected.preferredContact}</dd>
                      </div>
                    )}
                  </dl>

                  <div className="rm-contact-actions">
                    {selected.phone && (
                      <a href={`tel:${selected.phone}`} className="btn btn-outline-primary btn-sm">
                        <i className="bi bi-telephone-fill me-1" />
                        {isRtl ? 'اتصال بالعميل' : 'Call'}
                      </a>
                    )}
                    {selectedWaUrl && (
                      <a href={selectedWaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-success btn-sm">
                        <i className="bi bi-whatsapp me-1" />
                        WhatsApp
                      </a>
                    )}
                    {selected.email && (
                      <a href={`mailto:${selected.email}`} className="btn btn-outline-secondary btn-sm">
                        <i className="bi bi-envelope me-1" />
                        {isRtl ? 'إرسال بريد' : 'Email'}
                      </a>
                    )}
                  </div>
                </section>
              </div>

              {/* Right Column: Financial/Booking Request Info + Status Management */}
              <div className="rm-col">
                {/* D. Financial / Request Details Card */}
                <section className="rm-card">
                  <div className="rm-card-head">
                    <h4>
                      <i className={`bi ${isPurchase ? 'bi-cash-coin' : 'bi-calendar2-week'} me-2`} />
                      {isPurchase
                        ? isRtl ? 'تفاصيل التمويل والطلب' : 'Financial & Request Details'
                        : isRtl ? 'تفاصيل مدة الحجز والطلب' : 'Rental & Stay Details'}
                    </h4>
                  </div>

                  <dl className="rm-dl">
                    {isPurchase ? (
                      <>
                        {selected.paymentMethod && (
                          <div>
                            <dt>{isRtl ? 'طريقة السداد' : 'Payment Method'}</dt>
                            <dd>
                              {selected.paymentMethod}
                              {selected.financingRequired ? (isRtl ? ' · يتطلب تمويل' : ' · Financing') : ''}
                            </dd>
                          </div>
                        )}
                        <div>
                          <dt>{isRtl ? 'خطة / تمويل عقاري' : 'Financing Plan'}</dt>
                          <dd>
                            {selected.financingRequired
                              ? isRtl ? 'مطلوب تمويل عقاري' : 'Financing Required'
                              : isRtl ? 'لا يتطلب تمويل' : 'Self-funded / Cash Plan'}
                          </dd>
                        </div>
                        {selected.timeline && (
                          <div>
                            <dt>{isRtl ? 'الجدول الزمني المستهدف' : 'Target Timeline'}</dt>
                            <dd>{selected.timeline}</dd>
                          </div>
                        )}
                        {selected.preferredAppointment && (
                          <div>
                            <dt>{isRtl ? 'الموعد المفضل' : 'Preferred Appointment'}</dt>
                            <dd>
                              {new Date(selected.preferredAppointment).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}
                            </dd>
                          </div>
                        )}
                      </>
                    ) : (
                      <>
                        {selected.startDate && (
                          <div>
                            <dt>{isRtl ? 'تاريخ الوصول' : 'Check-in Date'}</dt>
                            <dd>{new Date(selected.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}</dd>
                          </div>
                        )}
                        {selected.endDate && (
                          <div>
                            <dt>{isRtl ? 'تاريخ المغادرة' : 'Check-out Date'}</dt>
                            <dd>{new Date(selected.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}</dd>
                          </div>
                        )}
                        {selected.duration && (
                          <div>
                            <dt>{isRtl ? 'المدة المطلوبة' : 'Requested Duration'}</dt>
                            <dd>{selected.duration}</dd>
                          </div>
                        )}
                      </>
                    )}
                  </dl>

                  {selected.notes && (
                    <div className="rm-notes-box mt-3">
                      <span className="rm-notes-label">
                        <i className="bi bi-chat-left-text me-1" />
                        {isRtl ? 'ملاحظات العميل (للقراءة فقط)' : 'Customer Notes'}
                      </span>
                      <p className="rm-notes-text mb-0">{selected.notes}</p>
                    </div>
                  )}

                  {!isPurchase && !selected.startDate && !selected.endDate && !selected.duration && !selected.notes && (
                    <p className="text-muted small mb-0 mt-2">
                      {isRtl ? 'لم يرفق العميل تفاصيل إضافية مع الطلب.' : 'No additional notes or stay preferences provided.'}
                    </p>
                  )}
                  {isPurchase && !selected.paymentMethod && !selected.timeline && !selected.notes && !selected.preferredAppointment && (
                    <p className="text-muted small mb-0 mt-2">
                      {isRtl ? 'لم يرفق العميل تفاصيل مالية إضافية.' : 'No additional financial details submitted.'}
                    </p>
                  )}
                </section>

                {!isPurchase && selected.startDate && selected.endDate && (
                  <section className="rm-card" aria-live="polite">
                    <div className="d-flex justify-content-between align-items-center gap-3 flex-wrap">
                      <div>
                        <h5 className="mb-1">{isRtl ? 'فحص توفر الفترة' : 'Rental availability'}</h5>
                        <p className="small text-muted mb-0">
                          {new Date(selected.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} – {new Date(selected.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}
                        </p>
                      </div>
                      <button type="button" className="btn btn-sm btn-brand" disabled={availabilityLoading}
                        onClick={checkAvailability}>
                        {availabilityLoading ? (isRtl ? 'جارٍ الفحص…' : 'Checking…') : (isRtl ? 'فحص التوفر' : 'Check Availability')}
                      </button>
                    </div>
                    {availabilityError && <div className="alert alert-danger py-2 mt-3 mb-0">{availabilityError}</div>}
                    {availability?.isAvailable && (
                      <div className="alert alert-success mt-3 mb-0" role="status">
                        {isRtl ? 'الفترة متاحة حاليًا. أعد الفحص عند التأكيد.' : 'The requested period is currently available. Availability is checked again when you confirm.'}
                      </div>
                    )}
                    {availability?.conflict && (
                      <div className="alert alert-warning mt-3 mb-0" role="status">
                        <strong>{isRtl ? 'تعارض في التوفر' : 'Date conflict detected'}</strong>
                        <p className="small mb-2 mt-1">
                          {new Date(availability.conflict.requestedStartDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} – {new Date(availability.conflict.requestedEndDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} {isRtl ? 'يتداخل مع حجز مؤكد' : 'overlaps a confirmed booking'} {new Date(availability.conflict.conflictingStartDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} – {new Date(availability.conflict.conflictingEndDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}.
                        </p>
                        <div className="d-flex gap-2 flex-wrap">
                          <button type="button" className="btn btn-sm btn-outline-dark" disabled={nearestDatesLoading}
                            onClick={findNearestDates}>
                            {nearestDatesLoading ? (isRtl ? 'جارٍ البحث…' : 'Searching…') : (isRtl ? 'أقرب المواعيد المتاحة' : 'Find Nearest Available Dates')}
                          </button>
                          <button type="button" className="btn btn-sm btn-dark" onClick={openAlternativeSearch}>
                            <i className="bi bi-search me-1" />{isRtl ? 'ابحث عن شاليه بديل' : 'Find Alternative Chalet'}
                          </button>
                        </div>
                      </div>
                    )}
                    {nearestDatesOpen && (
                      <div className="mt-3">
                        <h6>{isRtl ? 'أقرب المواعيد المتاحة' : 'Nearest available dates'}</h6>
                        {nearestDatesError && <div className="alert alert-danger py-2">{nearestDatesError}</div>}
                        {nearestDatesLoading ? <LoadingSkeleton count={2} /> : nearestDates.length ? (
                          <div className="d-grid gap-2">
                            {nearestDates.map((range) => {
                              const nights = Math.max(0, Math.round((new Date(range.endDate) - new Date(range.startDate)) / 86400000));
                              return <div key={`${range.startDate}-${range.endDate}`} className="d-flex justify-content-between align-items-center gap-2 flex-wrap border rounded p-2">
                                <span>{new Date(range.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} – {new Date(range.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} · {nights} {isRtl ? 'ليالٍ' : (nights === 1 ? 'night' : 'nights')}</span>
                                <button type="button" className="btn btn-sm btn-outline-primary" onClick={() => selectDateForConfirmation(range)}>
                                  {isRtl ? 'اختر للتأكيد' : 'Use for confirmation'}
                                </button>
                                <button type="button" className="btn btn-sm btn-outline-success" onClick={() => prepareDateDraft(range)}>
                                  <i className="bi bi-whatsapp me-1" />{isRtl ? 'مسودة WhatsApp' : 'WhatsApp Draft'}
                                </button>
                              </div>;
                            })}
                          </div>
                        ) : <p className="small text-muted mb-0">{isRtl ? 'لم يتم العثور على مواعيد متاحة ضمن نطاق البحث.' : 'No available dates were found in the search horizon.'}</p>}
                      </div>
                    )}
                  </section>
                )}

                {!isPurchase && confirmationSelection && (
                  <div className="alert alert-info d-flex justify-content-between align-items-center gap-2 flex-wrap" role="status">
                    <span>
                      {isRtl ? 'الاختيار المحدد للتأكيد:' : 'Selected agreement for confirmation:'}{' '}
                      <strong>{confirmationSelection.propertyTitle}</strong>{' · '}
                      {new Date(confirmationSelection.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} –{' '}
                      {new Date(confirmationSelection.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')}
                    </span>
                    <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setConfirmationSelection(null)}>
                      {isRtl ? 'إلغاء الاختيار' : 'Clear selection'}
                    </button>
                  </div>
                )}

                {!isPurchase && alternativeSearchOpen && (
                  <section className="rm-card" aria-label={isRtl ? 'Ø§Ù„Ø´Ø§Ù„ÙŠÙ‡Ø§Øª Ø§Ù„Ù…ØªØ§Ø­Ø©' : 'Available chalet alternatives'}>
                    <div className="d-flex justify-content-between align-items-start gap-2 mb-3">
                      <div>
                        <h5 className="mb-1">{isRtl ? 'Ø´Ø§Ù„ÙŠÙ‡Ø§Øª Ù…ØªØ§Ø­Ø© Ù„Ù„ÙØªØ±Ø©' : 'Available for requested dates'}</h5>
                        <p className="small text-muted mb-0">
                          {selected.startDate && new Date(selected.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} â€“{' '}
                          {selected.endDate && new Date(selected.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US')} · {isRtl ? 'النتائج للأدمن فقط. تواصل مع العميل يدويًا.' : 'Admin-only results. Contact the customer manually.'}
                        </p>
                      </div>
                      <button type="button" className="btn-close" aria-label="Close" onClick={() => {
                        clearAlternativeContext();
                        setAlternativeSearchOpen(false);
                      }} />
                    </div>
                    <div className="row g-2 align-items-end mb-3">
                      <div className="col-md-4">
                        <label className="form-label" htmlFor="alternative-village">{isRtl ? 'Ø§Ù„Ù‚Ø±ÙŠØ©' : 'Village'}</label>
                        <select id="alternative-village" className="form-select" value={alternativeFilters.villageId}
                          onChange={(e) => setAlternativeFilters((prev) => ({ ...prev, villageId: e.target.value }))}>
                          <option value="">{isRtl ? 'ÙƒÙ„ Ø§Ù„Ù‚Ø±Ù‰' : 'All villages'}</option>
                          {villages.map((village) => <option key={village.id} value={village.id}>{isRtl ? village.nameAr || village.name : village.name}</option>)}
                        </select>
                      </div>
                      <div className="col-md-4">
                        <label className="form-label" htmlFor="alternative-type">{isRtl ? 'Ù†ÙˆØ¹ Ø§Ù„ÙˆØ­Ø¯Ø©' : 'Unit type'}</label>
                        <select id="alternative-type" className="form-select" value={alternativeFilters.propertyTypeId}
                          onChange={(e) => setAlternativeFilters((prev) => ({ ...prev, propertyTypeId: e.target.value }))}>
                          <option value="">{isRtl ? 'ÙƒÙ„ Ø§Ù„Ø£Ù†ÙˆØ§Ø¹' : 'All types'}</option>
                          {propertyTypes.map((type) => <option key={type.id} value={type.id}>{type.name}</option>)}
                        </select>
                      </div>
                      <div className="col-md-4">
                        <label className="form-label" htmlFor="alternative-bedrooms">{isRtl ? 'ØºØ±Ù Ø§Ù„Ù†ÙˆÙ…' : 'Bedrooms'}</label>
                        <input id="alternative-bedrooms" type="number" min="0" max="30" className="form-control"
                          value={alternativeFilters.bedrooms}
                          onChange={(e) => setAlternativeFilters((prev) => ({ ...prev, bedrooms: e.target.value }))} />
                      </div>
                      <div className="col-12 d-flex justify-content-end gap-2">
                        <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => {
                          const cleared = { villageId: '', propertyTypeId: '', bedrooms: '' };
                          setAlternativeFilters(cleared);
                          loadAlternativeRentals(selected.id, cleared, 1);
                        }}>{isRtl ? 'Ù…Ø³Ø­ Ø§Ù„ÙÙ„Ø§ØªØ±' : 'Clear filters'}</button>
                        <button type="button" className="btn btn-sm btn-brand" disabled={alternativeLoading}
                          onClick={() => loadAlternativeRentals(selected.id, alternativeFilters, 1)}>{isRtl ? 'Ø¨Ø­Ø«' : 'Search'}</button>
                      </div>
                    </div>
                    {alternativeError && <div className="alert alert-danger py-2">{alternativeError}</div>}
                    {alternativeLoading ? <p className="text-muted small">{isRtl ? 'Ø¬Ø§Ø±Ù Ø§Ù„Ø¨Ø­Ø«â€¦' : 'Searching available chaletsâ€¦'}</p> : (
                      <div className="d-grid gap-2">
                        {alternativeResults.map((property) => <article key={property.id} className="d-flex gap-3 align-items-center border rounded-3 p-2 flex-wrap">
                          <button type="button" className="btn p-0 border-0" onClick={() => setViewPropertyId(property.id)} aria-label={`View ${property.title}`}>
                            <img src={property.primaryImageUrl || '/images/property-fallback.svg'} alt="" loading="lazy"
                              style={{ width: 88, height: 68, objectFit: 'cover', borderRadius: 8 }} />
                          </button>
                          <div className="flex-grow-1 min-w-0">
                            <button type="button" className="btn btn-link p-0 text-start fw-semibold" onClick={() => setViewPropertyId(property.id)}>{property.title}</button>
                            <div className="small text-muted">{property.villageName} · {property.propertyType} · {property.bedrooms ?? '—'} {isRtl ? 'ØºØ±Ù' : 'beds'} · {property.bathrooms ?? '—'} {isRtl ? 'Ø­Ù…Ø§Ù…' : 'baths'}</div>
                            <div className="small">{Number(property.price).toLocaleString()} {property.currency}</div>
                          </div>
                          <button type="button" className="btn btn-sm btn-outline-primary"
                            onClick={() => selectPropertyForConfirmation(property)}>
                            {isRtl ? 'اختر للتأكيد' : 'Use for confirmation'}
                          </button>
                          <button type="button" className="btn btn-sm btn-outline-success"
                            onClick={() => preparePropertyDraft(property)}>
                            <i className="bi bi-whatsapp me-1" />{isRtl ? 'مسودة WhatsApp' : 'WhatsApp Draft'}
                          </button>
                        </article>)}
                        {!alternativeResults.length && !alternativeLoading && <p className="text-muted small mb-0">{isRtl ? 'Ù„Ø§ ØªÙˆØ¬Ø¯ Ø´Ø§Ù„ÙŠÙ‡Ø§Øª Ù…ØªØ§Ø­Ø© Ù„Ù‡Ø°Ù‡ Ø§Ù„ÙØªØ±Ø©.' : 'No available chalets match these filters.'}</p>}
                      </div>
                    )}
                    {alternativeTotalPages > 1 && <div className="d-flex justify-content-between mt-3">
                      <button type="button" className="btn btn-sm btn-outline-secondary" disabled={alternativePage <= 1 || alternativeLoading}
                        onClick={() => loadAlternativeRentals(selected.id, alternativeFilters, alternativePage - 1)}>{isRtl ? 'Ø§Ù„Ø³Ø§Ø¨Ù‚' : 'Previous'}</button>
                      <span className="small align-self-center">{alternativePage} / {alternativeTotalPages}</span>
                      <button type="button" className="btn btn-sm btn-outline-secondary" disabled={alternativePage >= alternativeTotalPages || alternativeLoading}
                        onClick={() => loadAlternativeRentals(selected.id, alternativeFilters, alternativePage + 1)}>{isRtl ? 'Ø§Ù„ØªØ§Ù„ÙŠ' : 'Next'}</button>
                    </div>}
                  </section>
                )}

                {/* E. Status Management & Internal Admin Notes */}
                <section className="rm-card rm-status-card">
                  <div className="rm-card-head">
                    <h4>
                      <i className="bi bi-sliders2 me-2" />
                      {isRtl ? 'إدارة حالة الطلب والملاحظات الداخلية' : 'Status & Internal Workflow'}
                    </h4>
                  </div>

                  {modalError && (
                    <div className="alert alert-danger py-2 px-3 small mb-3" role="alert">
                      <i className="bi bi-exclamation-triangle-fill me-2" />
                      {modalError}
                    </div>
                  )}

                  <div className="rm-current-status-row mb-3">
                    <span className="small text-muted">{isRtl ? 'الحالة الحالية:' : 'Current status:'}</span>
                    <span className={`badge-status ${formatStatusClass(selected.status)}`}>
                      {getStatusLabel(selected.status)}
                    </span>
                  </div>

                  {allowedNextStatuses.length === 0 ? (
                    <div className="alert alert-secondary small mb-0">
                      <i className="bi bi-lock-fill me-1" />
                      {isRtl
                        ? 'هذه المعاملة في حالة نهائية ولا يمكن نقلها لحالة أخرى.'
                        : 'This request is in a terminal state and cannot transition further.'}
                    </div>
                  ) : (
                    <>
                      <div className="darcom-field">
                        <label htmlFor="req-status">
                          {isRtl ? 'نقل الحالة إلى' : 'Transition status to'}
                        </label>
                        <select
                          id="req-status"
                          className="form-select"
                          value={nextStatus}
                          onChange={(e) => {
                            setNextStatus(e.target.value);
                            setModalError('');
                          }}
                          disabled={busy}
                        >
                          <option value="">{isRtl ? 'اختر الحالة الجديدة…' : 'Select next status…'}</option>
                          {allowedNextStatuses.map((s) => (
                            <option key={s} value={s}>
                              {getStatusLabel(s)}
                            </option>
                          ))}
                        </select>
                      </div>

                      <div className="darcom-field mt-3">
                        <label htmlFor="req-notes">
                          {isRtl ? 'ملاحظات الإدارة الداخلية (لا تظهر للعميل)' : 'Internal Admin Notes (Private)'}
                        </label>
                        <textarea
                          id="req-notes"
                          rows="3"
                          className="form-control"
                          placeholder={isRtl ? 'أضف ملاحظات المتابعة الداخلية أو تفاصيل التفاوض…' : 'Internal follow-up notes…'}
                          value={notes}
                          onChange={(e) => setNotes(e.target.value)}
                          disabled={busy}
                        />
                      </div>

                      <div className="d-flex justify-content-end gap-2 mt-4 flex-wrap">
                        <button
                          type="button"
                          className="btn btn-outline-secondary"
                          onClick={() => { clearAlternativeContext(); setSelected(null); }}
                          disabled={busy}
                        >
                          {t('common.close', isRtl ? 'إغلاق' : 'Close')}
                        </button>
                        <button
                          type="button"
                          className="btn btn-brand"
                          disabled={!nextStatus || busy}
                          onClick={applyStatus}
                        >
                          {busy ? (
                            <span>
                              <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true" />
                              {isRtl ? 'جارٍ الحفظ…' : 'Saving…'}
                            </span>
                          ) : (
                            isRtl ? 'حفظ وتحديث الحالة' : 'Save & Update Status'
                          )}
                        </button>
                      </div>
                    </>
                  )}
                </section>
              </div>
            </div>
          </div>
        </Modal>
      )}

      {viewPropertyId && (
        <AdminPropertyDetailsModal
          propertyId={viewPropertyId}
          onClose={() => setViewPropertyId(null)}
        />
      )}
    </div>
  );
}
