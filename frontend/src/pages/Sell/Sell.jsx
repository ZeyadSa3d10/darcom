import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import Breadcrumbs from '../../components/Breadcrumbs/Breadcrumbs.jsx';
import FormField, { mapFieldErrors } from '../../components/FormField/FormField.jsx';
import LocationCombobox from '../../components/LocationCombobox/LocationCombobox.jsx';
import EmptyState from '../../components/EmptyState/EmptyState.jsx';
import LoadingSkeleton from '../../components/LoadingSkeleton/LoadingSkeleton.jsx';
import { useToast } from '../../components/Toast/Toast.jsx';
import { useAuth } from '../../context/AuthContext.jsx';
import { usePurpose } from '../../context/PurposeContext.jsx';
import { locationService } from '../../services/locationService.js';
import { listingRequestService } from '../../services/listingRequestService.js';
import { cleanPhoneNumber, normalizeDigits } from '../../utils/phoneUtils.js';
import { useSeo } from '../../hooks/useSeo.js';
import { useCmsSeo } from '../../hooks/useCmsSeo.js';
import './Sell.css';

const STATUS_LABELS = {
  Pending: { text: 'قيد المراجعة', class: 'badge-pending' },
  Contacted: { text: 'تم التواصل', class: 'badge-contacted' },
  InspectionScheduled: { text: 'موعد المعاينة محدد', class: 'badge-scheduled' },
  Inspected: { text: 'تمت المعاينة', class: 'badge-inspected' },
  Completed: { text: 'تم نشر الوحدة', class: 'badge-completed' },
  Rejected: { text: 'مرفوض', class: 'badge-rejected' },
};

export default function Sell() {
  const cmsSeo = useCmsSeo('sell');
  useSeo({
    title: cmsSeo?.title || 'اعرض عقارك في الساحل الشمالي | Darcom',
    description: cmsSeo?.description || 'اعرض وحدتك أو شاليهك في الساحل الشمالي مع داركم للمعاينة والتسويق الاحترافي.',
    image: cmsSeo?.image || undefined,
  });

  const { user, loading: authLoading, isAuthenticated, refreshUser } = useAuth();
  const { isRental } = usePurpose();
  const toast = useToast();

  const [villages, setVillages] = useState([]);
  const [zones, setZones] = useState([]);
  const [loadingVillages, setLoadingVillages] = useState(true);
  const [loadingZones, setLoadingZones] = useState(false);

  const [form, setForm] = useState({
    purpose: isRental ? 'Rent' : 'Sale',
    villageId: '',
    manualVillageName: '',
    zoneId: '',
    manualZoneName: '',
    buildingNumber: '',
    unitNumber: '',
    phoneNumber: user?.phoneNumber || '',
    whatsAppNumber: user?.whatsAppNumber || '',
  });

  const [errors, setErrors] = useState({});
  const [submitError, setSubmitError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [submittedRequest, setSubmittedRequest] = useState(null);

  const [myRequests, setMyRequests] = useState([]);
  const [requestsLoading, setRequestsLoading] = useState(false);

  // Load villages on mount
  useEffect(() => {
    let active = true;
    locationService.getVillages()
      .then((res) => {
        if (active) {
          setVillages(res.data || []);
          setLoadingVillages(false);
        }
      })
      .catch(() => {
        if (active) setLoadingVillages(false);
      });
    return () => { active = false; };
  }, []);

  // Sync phone number when user logs in
  useEffect(() => {
    if (user) {
      setForm((prev) => ({
        ...prev,
        phoneNumber: prev.phoneNumber || user.phoneNumber || '',
        whatsAppNumber: prev.whatsAppNumber || user.whatsAppNumber || '',
      }));
    }
  }, [user]);

  // Load zones when villageId changes
  useEffect(() => {
    if (!form.villageId) {
      setZones([]);
      return;
    }
    setLoadingZones(true);
    locationService.getZones(form.villageId)
      .then((res) => {
        setZones(res.data || []);
      })
      .catch(() => {
        setZones([]);
      })
      .finally(() => {
        setLoadingZones(false);
      });
  }, [form.villageId]);

  // Load user's submitted requests
  const loadMyRequests = useCallback(async () => {
    if (!isAuthenticated) return;
    setRequestsLoading(true);
    try {
      const res = await listingRequestService.myRequests(1, 20);
      setMyRequests(res.data?.data || []);
    } catch {
      setMyRequests([]);
    } finally {
      setRequestsLoading(false);
    }
  }, [isAuthenticated]);

  useEffect(() => {
    loadMyRequests();
  }, [loadMyRequests]);

  const handleVillageComboChange = ({ id, manualText }) => {
    setForm((prev) => ({
      ...prev,
      villageId: id ? String(id) : '',
      manualVillageName: id ? '' : manualText,
      zoneId: '',
      manualZoneName: '',
    }));
    setErrors((prev) => ({ ...prev, villageId: '', zoneId: '' }));
    setSubmitError('');
  };

  const handleZoneComboChange = ({ id, manualText }) => {
    setForm((prev) => ({
      ...prev,
      zoneId: id ? String(id) : '',
      manualZoneName: id ? '' : manualText,
    }));
    setErrors((prev) => ({ ...prev, zoneId: '' }));
    setSubmitError('');
  };

  const handleChange = (field) => (e) => {
    let val = e.target.value;
    if (
      field === 'phoneNumber' ||
      field === 'whatsAppNumber' ||
      field === 'buildingNumber' ||
      field === 'unitNumber'
    ) {
      val = normalizeDigits(val);
    }
    setForm((prev) => ({ ...prev, [field]: val }));
    setErrors((prev) => ({ ...prev, [field]: '' }));
    setSubmitError('');
  };

  const handleUseSamePhoneForWhatsApp = () => {
    setForm((prev) => ({ ...prev, whatsAppNumber: prev.phoneNumber }));
    setErrors((prev) => ({ ...prev, whatsAppNumber: '' }));
    setSubmitError('');
  };

  const validate = () => {
    const newErrors = {};
    if (!form.villageId && !form.manualVillageName?.trim()) {
      newErrors.villageId = 'يرجى اختيار القرية من القائمة أو كتابة اسمها يدوياً';
    }
    if (!form.buildingNumber?.trim()) newErrors.buildingNumber = 'يرجى إدخال رقم العمارة / المبنى';
    if (!form.unitNumber?.trim()) newErrors.unitNumber = 'يرجى إدخال رقم الشاليه / الوحدة';

    const cleanPhone = cleanPhoneNumber(form.phoneNumber);
    if (!cleanPhone) {
      newErrors.phoneNumber = 'يرجى إدخال رقم الهاتف للتواصل';
    } else if (!/^\+?\d{8,20}$/.test(cleanPhone)) {
      newErrors.phoneNumber = 'يرجى إدخال رقم هاتف صحيح (8 أرقام على الأقل بدون حروف)';
    }

    const cleanWa = cleanPhoneNumber(form.whatsAppNumber);
    if (!cleanWa) {
      newErrors.whatsAppNumber = 'يرجى إدخال رقم الواتساب للتواصل';
    } else if (!/^\+?\d{8,20}$/.test(cleanWa)) {
      newErrors.whatsAppNumber = 'يرجى إدخال رقم واتساب صحيح (8 أرقام على الأقل بدون حروف)';
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (submitting) return;
    if (!isAuthenticated) {
      toast.error('يرجى تسجيل الدخول أولاً لتقديم طلب عرض عقارك');
      return;
    }
    setSubmitError('');
    if (!validate()) return;

    setSubmitting(true);
    try {
      const payload = {
        villageId: form.villageId ? parseInt(form.villageId, 10) : null,
        zoneId: form.zoneId ? parseInt(form.zoneId, 10) : null,
        manualVillageName: form.villageId ? null : form.manualVillageName?.trim() || null,
        manualZoneName: form.zoneId ? null : form.manualZoneName?.trim() || null,
        purpose: form.purpose || 'Sale',
        buildingNumber: normalizeDigits(form.buildingNumber).trim(),
        unitNumber: normalizeDigits(form.unitNumber).trim(),
        phoneNumber: cleanPhoneNumber(form.phoneNumber),
        whatsAppNumber: cleanPhoneNumber(form.whatsAppNumber) || null,
      };

      const res = await listingRequestService.submit(payload);
      const created = res.data;
      setSubmittedRequest(created);
      toast.success(res.message || 'تم إرسال طلبك بنجاح!');
      refreshUser?.().catch(() => {});
      loadMyRequests();
    } catch (err) {
      const rawErrors = err?.errors || err?.response?.data?.errors || [];
      const fieldErrors = mapFieldErrors({ errors: rawErrors });
      if (fieldErrors.manualVillageName && !fieldErrors.villageId) {
        fieldErrors.villageId = fieldErrors.manualVillageName;
      }
      if (fieldErrors.manualZoneName && !fieldErrors.zoneId) {
        fieldErrors.zoneId = fieldErrors.manualZoneName;
      }
      if (Object.keys(fieldErrors).length > 0) {
        setErrors((prev) => ({ ...prev, ...fieldErrors }));
      }
      const firstFieldMsg = Array.isArray(rawErrors) && rawErrors.length > 0 ? rawErrors[0].message : '';
      const serverMsg =
        err?.message === 'Network Error'
          ? 'تعذر الاتصال بالخادم. يرجى التحقق من الاتصال والمحاولة مرة أخرى.'
          : (err?.message || err?.response?.data?.message);
      const msg =
        serverMsg && serverMsg !== 'Validation failed.'
          ? serverMsg
          : firstFieldMsg || serverMsg || 'فشل إرسال الطلب. يرجى المحاولة مرة أخرى.';
      setSubmitError(msg);
      toast.error(msg);
    } finally {
      setSubmitting(false);
    }
  };

  const handleReset = () => {
    setSubmittedRequest(null);
    setSubmitError('');
    setForm({
      purpose: isRental ? 'Rent' : 'Sale',
      villageId: '',
      manualVillageName: '',
      zoneId: '',
      manualZoneName: '',
      buildingNumber: '',
      unitNumber: '',
      phoneNumber: user?.phoneNumber || '',
      whatsAppNumber: user?.whatsAppNumber || '',
    });
    setErrors({});
  };

  return (
    <main className="sell-page container">
      <Breadcrumbs
        items={[
          { label: 'الرئيسية', to: '/' },
          { label: 'اعرض عقارك' },
        ]}
      />

      <header className="sell-header">
        <h1>اعرض عقارك في الساحل الشمالي</h1>
        <p className="text-muted">
          خطوة واحدة تفصلك عن تسويق وحدتك. املأ بيانات الموقع، وسيقوم فريق داركم بالتواصل معك لتحديد موعد المعاينة وتصوير الوحدة مجانًا ونشرها.
        </p>
      </header>

      {/* How it works simple 3 steps */}
      <section className="listing-steps-bar">
        <div className="listing-step">
          <div className="step-icon"><i className="bi bi-geo-alt-fill" /></div>
          <div className="step-content">
            <h4>1. قدّم بيانات الوحدة</h4>
            <p>حدّد القرية والمنطقة ورقم الشاليه ورقم هاتفك للتواصل.</p>
          </div>
        </div>
        <div className="listing-step">
          <div className="step-icon"><i className="bi bi-camera-fill" /></div>
          <div className="step-content">
            <h4>2. المعاينة والتصوير</h4>
            <p>فريقنا هيزور الوحدة ويعاينها ويصورها بأعلى جودة احترافية.</p>
          </div>
        </div>
        <div className="listing-step">
          <div className="step-icon"><i className="bi bi-rocket-takeoff-fill" /></div>
          <div className="step-content">
            <h4>3. النشر وجلب المشترين</h4>
            <p>هننشر وحدتك على المنصة ونتولى التواصل والتسويق لعملاء داركم.</p>
          </div>
        </div>
      </section>

      {authLoading ? (
        <div className="sell-card">
          <LoadingSkeleton count={4} />
        </div>
      ) : !isAuthenticated ? (
        <div className="sell-card auth-prompt-card text-center">
          <i className="bi bi-person-lock fs-1 text-primary mb-3 d-block" />
          <h3>تسجيل الدخول مطلوب</h3>
          <p className="text-muted mb-4">
            يرجى تسجيل الدخول بحسابك لمتابعة حالة طلب عرض العقار ومواعيد المعاينة مع فريق داركم.
          </p>
          <div className="d-flex justify-content-center gap-3 flex-wrap">
            <Link to="/login?redirect=/sell" className="btn btn-brand">تسجيل الدخول</Link>
            <Link to="/register?redirect=/sell" className="btn btn-outline-secondary">إنشاء حساب جديد</Link>
          </div>
        </div>
      ) : submittedRequest ? (
        <section className="sell-card success-card text-center">
          <div className="success-icon mb-3">
            <i className="bi bi-check-circle-fill text-success fs-1" />
          </div>
          <h2>تم استلام طلبك بنجاح!</h2>
          <div className="request-number-pill">
            رقم الطلب: <strong>{submittedRequest.requestNumber}</strong>
          </div>
          <p className="success-message mt-3">
            فريق Darcom هيتواصل معاك قريبًا على الرقم{' '}
            <strong dir="ltr">{submittedRequest.phoneNumber}</strong> لتحديد موعد المعاينة وزيارة الوحدة.
          </p>
          <div className="request-summary-box text-start my-4">
            <div>
              <strong>نوع الطلب:</strong> {submittedRequest.purpose === 'Rent' ? 'عرض للإيجار' : 'عرض للبيع'}
            </div>
            <div>
              <strong>القرية:</strong> {submittedRequest.villageNameAr || submittedRequest.villageName}
              {submittedRequest.manualVillageName && !submittedRequest.villageId && (
                <span className="badge bg-warning-subtle text-dark ms-2">إدخال يدوي</span>
              )}
            </div>
            <div>
              <strong>المنطقة:</strong> {submittedRequest.zoneNameAr || submittedRequest.zoneName || 'غير محددة'}
              {submittedRequest.manualZoneName && !submittedRequest.zoneId && (
                <span className="badge bg-warning-subtle text-dark ms-2">إدخال يدوي</span>
              )}
            </div>
            <div><strong>رقم المبنى:</strong> {submittedRequest.buildingNumber}</div>
            <div><strong>رقم الوحدة:</strong> {submittedRequest.unitNumber}</div>
            {submittedRequest.whatsAppNumber && (
              <div><strong>الواتساب:</strong> <span dir="ltr">{submittedRequest.whatsAppNumber}</span></div>
            )}
          </div>
          <div className="d-flex flex-wrap justify-content-center gap-3">
            <a
              href={`https://wa.me/201001234500?text=${encodeURIComponent(`السلام عليكم، قدمت طلب عرض وحدة برقم ${submittedRequest.requestNumber} في قرية ${submittedRequest.villageNameAr || submittedRequest.villageName}. أرغب في التنسيق لموعد المعاينة.`)}`}
              target="_blank"
              rel="noreferrer"
              className="btn btn-success d-inline-flex align-items-center gap-2"
            >
              <i className="bi bi-whatsapp"></i>
              <span>تأكيد موعد المعاينة عبر واتساب</span>
            </a>
            <button type="button" className="btn btn-outline-secondary" onClick={handleReset}>
              تقديم طلب لوحدة أخرى
            </button>
            <Link to="/profile" className="btn btn-outline-dark">
              عرض كل طلباتي
            </Link>
          </div>
        </section>
      ) : (
        <section className="sell-card">
          <h2>بيانات الوحدة والموقع</h2>
          <p className="text-muted mb-4">
            أدخل فقط الموقع ورقم هاتفك؛ فريقنا سيتولى تسجيل كافة المواصفات والأسعار والصور خلال المعاينة.
          </p>

          <form onSubmit={handleSubmit} noValidate>
            {submitError && (
              <div className="alert alert-danger mb-3" role="alert">
                {submitError}
              </div>
            )}

            <FormField id="req-purpose" label="نوع العرض المطلوب" required error={errors.purpose}>
              <div id="req-purpose" className="purpose-toggle" role="group" aria-label="نوع العرض المطلوب">
                <button
                  type="button"
                  id="req-purpose-sale"
                  className={`purpose-option ${form.purpose === 'Sale' ? 'active' : ''}`}
                  aria-pressed={form.purpose === 'Sale'}
                  onClick={() => {
                    setForm((prev) => ({ ...prev, purpose: 'Sale' }));
                    setErrors((prev) => ({ ...prev, purpose: '' }));
                    setSubmitError('');
                  }}
                >
                  <i className="bi bi-tag-fill" />
                  <span>عرض للبيع</span>
                </button>
                <button
                  type="button"
                  id="req-purpose-rent"
                  className={`purpose-option ${form.purpose === 'Rent' ? 'active' : ''}`}
                  aria-pressed={form.purpose === 'Rent'}
                  onClick={() => {
                    setForm((prev) => ({ ...prev, purpose: 'Rent' }));
                    setErrors((prev) => ({ ...prev, purpose: '' }));
                    setSubmitError('');
                  }}
                >
                  <i className="bi bi-calendar-check-fill" />
                  <span>عرض للإيجار</span>
                </button>
              </div>
            </FormField>

            <div className="form-grid-2">
              <FormField id="req-village" label="القرية بالساحل الشمالي" required error={errors.villageId}>
                <LocationCombobox
                  id="req-village"
                  options={villages}
                  selectedId={form.villageId}
                  manualText={form.manualVillageName}
                  onChange={handleVillageComboChange}
                  placeholder={loadingVillages ? 'جاري تحميل القرى…' : 'ابحث واختر القرية أو اكتب اسمها…'}
                  disabled={loadingVillages}
                  invalid={!!errors.villageId}
                  emptyHint="لا توجد قرية مطابقة في القائمة — اكتب الاسم للمتابعة"
                  ariaLabel="القرية بالساحل الشمالي"
                />
                {!form.villageId && form.manualVillageName?.trim() && (
                  <small className="text-muted d-block mt-1">
                    سيتم تسجيل اسم القرية يدويًا للمراجعة من فريق داركم.
                  </small>
                )}
              </FormField>

              <FormField id="req-zone" label="المنطقة داخل القرية (اختياري)" error={errors.zoneId}>
                <LocationCombobox
                  id="req-zone"
                  options={form.villageId ? zones : []}
                  selectedId={form.zoneId}
                  manualText={form.manualZoneName}
                  onChange={handleZoneComboChange}
                  placeholder={
                    loadingZones
                      ? 'جاري تحميل المناطق…'
                      : 'اختر المنطقة أو اكتب اسمها يدوياً…'
                  }
                  disabled={loadingZones}
                  invalid={!!errors.zoneId}
                  emptyHint={
                    form.villageId
                      ? 'لا توجد مناطق مسجلة لهذه القرية — يمكنك كتابة اسم المنطقة يدويًا'
                      : 'اكتب اسم المنطقة يدويًا أو اختر القرية أولاً'
                  }
                  ariaLabel="المنطقة داخل القرية"
                />
              </FormField>
            </div>

            <div className="form-grid-2">
              <FormField id="req-building" label="رقم العمارة / المبنى" required error={errors.buildingNumber}>
                <input
                  id="req-building"
                  type="text"
                  placeholder="مثال: عمارة 14 أو مبنى B"
                  className={`form-control ${errors.buildingNumber ? 'is-invalid' : ''}`}
                  value={form.buildingNumber}
                  onChange={handleChange('buildingNumber')}
                />
              </FormField>

              <FormField id="req-unit" label="رقم الشاليه / الوحدة" required error={errors.unitNumber}>
                <input
                  id="req-unit"
                  type="text"
                  placeholder="مثال: شاليه 204 أو وحدة 5"
                  className={`form-control ${errors.unitNumber ? 'is-invalid' : ''}`}
                  value={form.unitNumber}
                  onChange={handleChange('unitNumber')}
                />
              </FormField>
            </div>

            <div className="form-grid-2">
              <FormField id="req-phone" label="رقم الهاتف للتواصل وتنسيق المعاينة" required error={errors.phoneNumber}>
                <input
                  id="req-phone"
                  type="tel"
                  dir="ltr"
                  placeholder="01XXXXXXXXX"
                  className={`form-control ${errors.phoneNumber ? 'is-invalid' : ''}`}
                  value={form.phoneNumber}
                  onChange={handleChange('phoneNumber')}
                />
                <small className="text-muted d-block mt-1">
                  سيتصل بك منسق المعاينات من داركم على هذا الرقم.
                </small>
              </FormField>

              <FormField id="req-whatsapp" label="رقم الواتساب" required error={errors.whatsAppNumber}>
                <input
                  id="req-whatsapp"
                  type="tel"
                  dir="ltr"
                  placeholder="01XXXXXXXXX"
                  className={`form-control ${errors.whatsAppNumber ? 'is-invalid' : ''}`}
                  value={form.whatsAppNumber}
                  onChange={handleChange('whatsAppNumber')}
                />
                <div className="d-flex align-items-center justify-content-between gap-2 mt-1">
                  <small className="text-muted">لإرسال تفاصيل المعاينة بسرعة.</small>
                  {form.phoneNumber && form.whatsAppNumber !== form.phoneNumber && (
                    <button
                      type="button"
                      className="btn btn-link btn-sm p-0 sell-inline-action"
                      onClick={handleUseSamePhoneForWhatsApp}
                    >
                      استخدام نفس رقم الهاتف
                    </button>
                  )}
                </div>
              </FormField>
            </div>

            <div className="mt-4">
              <button
                type="submit"
                className="btn btn-brand btn-lg w-100"
                disabled={submitting}
              >
                {submitting ? (
                  <span>
                    <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true" />
                    جاري إرسال الطلب…
                  </span>
                ) : (
                  'إرسال طلب المعاينة'
                )}
              </button>
            </div>
          </form>
        </section>
      )}

      {/* User previous listing requests */}
      {isAuthenticated && (
        <section className="tracker">
          <h2>طلباتي السابقة لعرض العقارات</h2>
          {requestsLoading ? (
            <LoadingSkeleton count={3} />
          ) : myRequests.length === 0 ? (
            <EmptyState
              icon="bi-houses"
              title="لا توجد طلبات سابقة"
              message="ستظهر طلباتك المقدمة ومواعيد المعاينة وحالة النشر هنا."
            />
          ) : (
            <div className="tracker-list">
              {myRequests.map((req) => {
                const statusMeta = STATUS_LABELS[req.status] || { text: req.status, class: '' };
                return (
                  <div key={req.id} className="tracker-row">
                    <div>
                      <div className="d-flex align-items-center gap-2 mb-1 flex-wrap">
                        <strong>{req.villageNameAr || req.villageName}</strong>
                        {req.manualVillageName && !req.villageId && (
                          <span className="badge bg-warning-subtle text-dark border">إدخال يدوي</span>
                        )}
                        {(req.zoneNameAr || req.zoneName) && (
                          <span className="text-muted">· {req.zoneNameAr || req.zoneName}</span>
                        )}
                        {req.purpose && (
                          <span className="badge bg-info-subtle text-dark border">
                            {req.purpose === 'Rent' ? 'إيجار' : 'بيع'}
                          </span>
                        )}
                      </div>
                      <div className="text-meta">
                        <span>مبنى: {req.buildingNumber} · وحدة: {req.unitNumber}</span>
                        <span className="mx-2">·</span>
                        <span dir="ltr">رقم الطلب: {req.requestNumber}</span>
                      </div>
                      {req.inspectionDate && (
                        <div className="inspection-notice mt-1 text-primary">
                          <i className="bi bi-calendar-event me-1" />
                          موعد المعاينة: {new Date(req.inspectionDate).toLocaleDateString('ar-EG', { dateStyle: 'full' })}
                        </div>
                      )}
                    </div>
                    <div className="tracker-actions">
                      <span className={`badge-status ${statusMeta.class}`}>
                        {statusMeta.text}
                      </span>
                      {req.status === 'Completed' && req.propertyId && (
                        <Link to={`/properties/${req.propertyId}`} className="btn btn-outline-secondary btn-sm">
                          عرض العقار
                        </Link>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </section>
      )}
    </main>
  );
}
