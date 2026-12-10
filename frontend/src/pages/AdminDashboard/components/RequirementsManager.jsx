import { useCallback, useEffect, useState } from 'react';
import LoadingSkeleton from '../../../components/LoadingSkeleton/LoadingSkeleton.jsx';
import ErrorState from '../../../components/ErrorState/ErrorState.jsx';
import { useToast } from '../../../components/Toast/Toast.jsx';
import { useSettings } from '../../../context/SettingsContext.jsx';
import { adminService } from '../../../services/adminService.js';

export default function RequirementsManager({ refreshTrigger = 0 }) {
  const { isRtl } = useSettings();
  const toast = useToast();

  const [requirements, setRequirements] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [statusFilter, setStatusFilter] = useState('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [detailReq, setDetailReq] = useState(null);

  // Status Modal
  const [activeReq, setActiveReq] = useState(null);
  const [newStatus, setNewStatus] = useState('Contacted');
  const [assignedStaffId, setAssignedStaffId] = useState('');
  const [leadNotes, setLeadNotes] = useState('');
  const [saving, setSaving] = useState(false);
  const [modalError, setModalError] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await adminService.getRequirements({
        status: statusFilter || undefined,
        page,
        pageSize: 20,
      });
      setRequirements(res.data?.data ?? []);
      setTotalPages(res.data?.totalPages ?? 1);
    } catch (e) {
      setError(e);
    } finally {
      setLoading(false);
    }
  }, [statusFilter, page]);

  useEffect(() => {
    loadData();
  }, [loadData, refreshTrigger]);

  const openStatusModal = (req) => {
    setActiveReq(req);
    setNewStatus(req.status || 'Contacted');
    setAssignedStaffId(req.assignedStaffId ? String(req.assignedStaffId) : '');
    setLeadNotes(req.notes || '');
    setModalError('');
  };

  const handleUpdateStatus = async (e) => {
    e.preventDefault();
    if (!activeReq || saving) return;
    setSaving(true);
    setModalError('');
    try {
      const trimmedStaff = assignedStaffId.trim();
      await adminService.setRequirementStatus(activeReq.id, {
        status: newStatus,
        assignedStaffId: trimmedStaff ? Number(trimmedStaff) : null,
        clearAssignedStaff: !trimmedStaff && Boolean(activeReq.assignedStaffId),
        notes: leadNotes,
      });
      toast.success(isRtl ? 'تم تحديث حالة طلب العميل بنجاح' : 'Requirement lead updated successfully.');
      setActiveReq(null);
      await loadData();
    } catch (err) {
      const fieldMessages = Array.isArray(err?.errors)
        ? err.errors.map((item) => item?.message).filter(Boolean)
        : [];
      const message = fieldMessages.length > 0
        ? fieldMessages.join(' ')
        : (err?.message || (isRtl ? 'تعذر تحديث حالة طلب العميل.' : 'Failed to update requirement status.'));
      setModalError(message);
      toast.error(message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="requirements-manager-panel">
      <div className="d-flex justify-content-between align-items-center mb-3">
        <div className="d-flex align-items-center gap-2">
          <label className="fw-bold fs-6">{isRtl ? 'تصفية حسب الحالة:' : 'Filter status:'}</label>
          <select
            className="form-select form-select-sm w-auto"
            value={statusFilter}
            onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}
          >
            <option value="">{isRtl ? 'جميع الحالات' : 'All Statuses'}</option>
            <option value="Pending">Pending (جديد)</option>
            <option value="Contacted">Contacted (تم التواصل)</option>
            <option value="Qualified">Qualified (مؤهل وجاد)</option>
            <option value="Closed">Closed (تم الاتفاق)</option>
            <option value="Rejected">Rejected (مرفوض)</option>
          </select>
        </div>
        <button type="button" className="btn btn-outline-secondary btn-sm" onClick={loadData}>
          <i className="bi bi-arrow-clockwise me-1"></i>
          {isRtl ? 'تحديث' : 'Refresh'}
        </button>
      </div>

      {loading && <LoadingSkeleton count={4} />}
      {error && <ErrorState error={error} onRetry={loadData} />}

      {!loading && !error && (
        <div className="table-responsive bg-white rounded shadow-sm border">
          <table className="table table-hover align-middle mb-0">
            <thead className="table-light">
              <tr>
                <th>Lead #</th>
                <th>Client</th>
                <th>Phone / Email</th>
                <th>Purpose</th>
                <th>Village / Zone</th>
                <th>Budget / Specs</th>
                <th>Status</th>
                <th>Assigned Staff</th>
                <th>Date</th>
                <th>{isRtl ? 'ملاحظات' : 'Notes'}</th>
                <th>{isRtl ? 'الإجراءات' : 'Actions'}</th>
              </tr>
            </thead>
            <tbody>
              {requirements.length === 0 ? (
                <tr>
                  <td colSpan="11" className="text-center py-4 text-muted">
                    No customer requirement leads found.
                  </td>
                </tr>
              ) : (
                requirements.map((r) => (
                  <tr key={r.id}>
                    <td><strong>REQ-{r.id}</strong></td>
                    <td>
                      <strong>{r.customerName}</strong>
                      {r.userId && <span className="badge bg-light text-dark ms-1">User #{r.userId}</span>}
                    </td>
                    <td>
                      <div dir="ltr"><strong>{r.customerPhone}</strong></div>
                      {r.whatsAppNumber && (
                        <div dir="ltr" className="small text-success">
                          <i className="bi bi-whatsapp me-1" />
                          {r.whatsAppNumber}
                        </div>
                      )}
                      <small className="text-muted">{r.customerEmail}</small>
                    </td>
                    <td><span className="badge bg-light text-dark">{r.purpose}</span></td>
                    <td>
                      <div>
                        <strong>{r.villageName || 'Any Village'}</strong>
                        {r.manualVillageName && !r.villageId && (
                          <span className="badge bg-warning-subtle text-dark border ms-1">Manual</span>
                        )}
                      </div>
                      {r.zoneName && (
                        <small className="text-muted">
                          {r.zoneName}
                          {r.manualZoneName && !r.zoneId ? ' (Manual)' : ''}
                        </small>
                      )}
                    </td>
                    <td className="small">
                      {r.minPrice || r.maxPrice ? (
                        <div>
                          {r.minPrice ? `≥ ${r.minPrice.toLocaleString()}` : ''}
                          {r.maxPrice ? ` ≤ ${r.maxPrice.toLocaleString()} EGP` : ''}
                        </div>
                      ) : (
                        <div className="text-muted">Any Budget</div>
                      )}
                      {r.bedrooms && <div>{r.bedrooms}+ Beds</div>}
                    </td>
                    <td>
                      <span className={`badge ${r.status === 'Closed' ? 'bg-success' : r.status === 'Qualified' ? 'bg-primary' : r.status === 'Contacted' ? 'bg-info text-dark' : r.status === 'Pending' ? 'bg-warning text-dark' : r.status === 'Rejected' ? 'bg-danger' : 'bg-secondary'}`}>
                        {r.status}
                      </span>
                    </td>
                    <td className="small">{r.assignedStaffName || 'Unassigned'}</td>
                    <td className="small text-muted">{new Date(r.createdAt).toLocaleDateString()}</td>
                    <td style={{ maxWidth: 180 }}>
                      <span className="d-inline-block text-truncate small" style={{ maxWidth: 150 }} title={r.notes || ''}>
                        {r.notes || (isRtl ? 'لا توجد ملاحظات' : 'No notes')}
                      </span>
                    </td>
                    <td>
                      <button type="button" className="btn btn-outline-secondary btn-sm me-1" onClick={() => setDetailReq(r)}>
                        {isRtl ? 'التفاصيل' : 'Details'}
                      </button>
                      <button
                        type="button"
                        className="btn btn-outline-brand btn-sm"
                        onClick={() => openStatusModal(r)}
                      >
                        Update
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {!loading && totalPages > 1 && (
        <div className="d-flex justify-content-center align-items-center gap-2 mt-3">
          <button className="btn btn-outline-secondary btn-sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>{isRtl ? 'السابق' : 'Previous'}</button>
          <span className="small">{page} / {totalPages}</span>
          <button className="btn btn-outline-secondary btn-sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>{isRtl ? 'التالي' : 'Next'}</button>
        </div>
      )}

      {detailReq && (
        <div className="modal show d-block" tabIndex="-1" role="dialog" style={{ backgroundColor: 'rgba(0,0,0,.5)', zIndex: 1060 }}>
          <div className="modal-dialog modal-dialog-centered modal-lg modal-dialog-scrollable" role="document">
            <div className="modal-content">
              <div className="modal-header"><h5 className="modal-title">{detailReq.customerName || 'Lead'} · REQ-{detailReq.id}</h5>
                <button type="button" className="btn-close" onClick={() => setDetailReq(null)} aria-label="Close" /></div>
              <div className="modal-body" dir={isRtl ? 'rtl' : 'ltr'}>
                <div className="row g-3">
                  <section className="col-md-6"><h6>{isRtl ? 'معلومات التواصل' : 'Contact'}</h6><dl>
                    <dt>{isRtl ? 'الهاتف' : 'Phone'}</dt><dd dir="ltr">{detailReq.customerPhone || '—'}</dd>
                    {detailReq.whatsAppNumber && <><dt>WhatsApp</dt><dd dir="ltr">{detailReq.whatsAppNumber}</dd></>}
                    <dt>Email</dt><dd>{detailReq.customerEmail || '—'}</dd></dl></section>
                  <section className="col-md-6"><h6>{isRtl ? 'تفاصيل الطلب' : 'Lead details'}</h6><dl>
                    <dt>{isRtl ? 'الحالة' : 'Status'}</dt><dd>{detailReq.status || '—'}</dd>
                    <dt>{isRtl ? 'الغرض' : 'Purpose'}</dt><dd>{detailReq.purpose || '—'}</dd>
                    <dt>{isRtl ? 'تاريخ الإنشاء' : 'Created'}</dt><dd>{detailReq.createdAt ? new Date(detailReq.createdAt).toLocaleString(isRtl ? 'ar-EG' : 'en-US') : '—'}</dd>
                    <dt>{isRtl ? 'الموظف المسؤول' : 'Assigned staff'}</dt><dd>{detailReq.assignedStaffName || '—'}</dd></dl></section>
                  <section className="col-md-6"><h6>{isRtl ? 'العقار المطلوب' : 'Property interest'}</h6><dl>
                    <dt>{isRtl ? 'القرية / المنطقة' : 'Village / zone'}</dt><dd>{detailReq.villageName || detailReq.manualVillageName || '—'}{(detailReq.zoneName || detailReq.manualZoneName) ? ` / ${detailReq.zoneName || detailReq.manualZoneName}` : ''}</dd>
                    <dt>{isRtl ? 'نوع العقار' : 'Property type'}</dt><dd>{detailReq.propertyTypeName || '—'}</dd>
                    <dt>{isRtl ? 'الميزانية' : 'Budget'}</dt><dd>{detailReq.minPrice || detailReq.maxPrice ? `${detailReq.minPrice?.toLocaleString() || '—'} – ${detailReq.maxPrice?.toLocaleString() || '—'} EGP` : '—'}</dd>
                    <dt>{isRtl ? 'غرف النوم' : 'Bedrooms'}</dt><dd>{detailReq.bedrooms ?? '—'}</dd>
                    <dt>{isRtl ? 'فترة الإيجار' : 'Rental dates'}</dt><dd>{detailReq.startDate || detailReq.endDate
                      ? `${detailReq.startDate ? new Date(detailReq.startDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US') : '—'} – ${detailReq.endDate ? new Date(detailReq.endDate).toLocaleDateString(isRtl ? 'ar-EG' : 'en-US') : '—'}`
                      : '—'}</dd>
                    <dt>{isRtl ? 'المرافق المطلوبة' : 'Amenities'}</dt><dd>{detailReq.desiredAmenities || '—'}</dd></dl></section>
                  <section className="col-md-6"><h6>{isRtl ? 'ملاحظات' : 'Notes'}</h6><p className="text-break" style={{ whiteSpace: 'pre-wrap' }}>{detailReq.notes || (isRtl ? 'لا توجد ملاحظات' : 'No notes provided')}</p></section>
                </div>
                <button type="button" className="btn btn-brand" onClick={() => { openStatusModal(detailReq); setDetailReq(null); }}>{isRtl ? 'تحديث الحالة' : 'Update lead'}</button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Update Modal */}
      {activeReq && (
        <div className="modal show d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,0.5)', zIndex: 1060 }}>
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content">
              <div className="modal-header">
                <h5 className="modal-title">Update Lead REQ-{activeReq.id}</h5>
                <button type="button" className="btn-close" disabled={saving} onClick={() => setActiveReq(null)}></button>
              </div>
              <form onSubmit={handleUpdateStatus}>
                <div className="modal-body">
                  {modalError && (
                    <div className="alert alert-danger py-2 small mb-3" role="alert">
                      {modalError}
                    </div>
                  )}
                  <div className="mb-3">
                    <label className="form-label fw-bold">Customer</label>
                    <p className="m-0 text-muted">{activeReq.customerName} ({activeReq.customerPhone})</p>
                  </div>
                  <div className="mb-3">
                    <label className="form-label fw-bold">Status</label>
                    <select
                      className="form-select"
                      value={newStatus}
                      disabled={saving}
                      onChange={(e) => {
                        setNewStatus(e.target.value);
                        setModalError('');
                      }}
                    >
                      <option value="Pending">Pending (قيد الانتظار)</option>
                      <option value="Contacted">Contacted (تم التواصل الأولي)</option>
                      <option value="Qualified">Qualified (مؤهل وجاد)</option>
                      <option value="Closed">Closed (تم الاتفاق والتعاقد)</option>
                      <option value="Rejected">Rejected (غير مناسب / ملغي)</option>
                    </select>
                  </div>
                  <div className="mb-3">
                    <label className="form-label fw-bold">Assign Staff User ID (Optional)</label>
                    <input
                      type="number"
                      min="1"
                      step="1"
                      className="form-control"
                      value={assignedStaffId}
                      disabled={saving}
                      onChange={(e) => {
                        setAssignedStaffId(e.target.value);
                        setModalError('');
                      }}
                      placeholder="e.g. 1"
                    />
                  </div>
                  <div className="mb-3">
                    <label className="form-label fw-bold">{isRtl ? 'ملاحظات داخلية' : 'Lead notes'}</label>
                    <textarea className="form-control" rows="4" value={leadNotes} disabled={saving}
                      onChange={(e) => setLeadNotes(e.target.value)} maxLength={3000} />
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-secondary" disabled={saving} onClick={() => setActiveReq(null)}>
                    Cancel
                  </button>
                  <button type="submit" className="btn btn-brand" disabled={saving}>
                    {saving && <span className="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>}
                    {saving ? 'Saving…' : 'Save Status'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

