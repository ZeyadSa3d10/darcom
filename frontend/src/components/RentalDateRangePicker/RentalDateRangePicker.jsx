import { useMemo, useState } from 'react';
import { useSettings } from '../../context/SettingsContext.jsx';
import './RentalDateRangePicker.css';

const MONTHS_EN = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];
const MONTHS_AR = [
  'يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو',
  'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر',
];
const WEEKDAYS_EN = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa'];
const WEEKDAYS_AR = ['أحد', 'إثنين', 'ثلاثاء', 'أربعاء', 'خميس', 'جمعة', 'سبت'];

function toIsoDate(d) {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function parseIsoDate(str) {
  if (!str) return null;
  const parts = str.split('-');
  if (parts.length !== 3) return null;
  const d = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
  if (Number.isNaN(d.getTime())) return null;
  d.setHours(0, 0, 0, 0);
  return d;
}

/**
 * Privacy-preserving Check-in / Check-out range picker for customers.
 * Intentionally does NOT accept or expose booked intervals or availability state.
 */
export default function RentalDateRangePicker({
  startDate = '',
  endDate = '',
  onChange,
  startError = '',
  endError = '',
}) {
  const { isRtl } = useSettings();
  const [activeField, setActiveField] = useState('start'); // 'start' | 'end'
  const [hoverIso, setHoverIso] = useState('');

  const today = useMemo(() => {
    const d = new Date();
    d.setHours(0, 0, 0, 0);
    return d;
  }, []);
  const todayIso = useMemo(() => toIsoDate(today), [today]);

  const parsedStart = useMemo(() => parseIsoDate(startDate), [startDate]);
  const parsedEnd = useMemo(() => parseIsoDate(endDate), [endDate]);

  const [viewMonth, setViewMonth] = useState(() => {
    const base = parsedStart && parsedStart >= today ? parsedStart : today;
    return new Date(base.getFullYear(), base.getMonth(), 1);
  });

  const year = viewMonth.getFullYear();
  const month = viewMonth.getMonth();
  const weekdays = isRtl ? WEEKDAYS_AR : WEEKDAYS_EN;
  const monthTitle = isRtl ? `${MONTHS_AR[month]} ${year}` : `${MONTHS_EN[month]} ${year}`;

  const canGoPrev = year > today.getFullYear() || (year === today.getFullYear() && month > today.getMonth());

  const prevMonth = () => {
    if (!canGoPrev) return;
    setViewMonth(new Date(year, month - 1, 1));
  };

  const nextMonth = () => {
    setViewMonth(new Date(year, month + 1, 1));
  };

  const nightsCount = useMemo(() => {
    if (!parsedStart || !parsedEnd || parsedEnd <= parsedStart) return 0;
    return Math.round((parsedEnd.getTime() - parsedStart.getTime()) / (1000 * 60 * 60 * 24));
  }, [parsedStart, parsedEnd]);

  const formatDisplay = (iso) => {
    const d = parseIsoDate(iso);
    if (!d) return isRtl ? 'اختر التاريخ' : 'Select date';
    return d.toLocaleDateString(isRtl ? 'ar-EG' : 'en-GB', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
    });
  };

  const handleDayClick = (cellDate, iso) => {
    if (cellDate < today) return;

    if (activeField === 'start' || !startDate || (startDate && endDate)) {
      const nextEnd = endDate && iso < endDate ? endDate : '';
      onChange?.({ startDate: iso, endDate: nextEnd });
      setActiveField('end');
      return;
    }

    // Selecting Check-out: if user clicks <= startDate, pivot it as new Check-in
    if (iso <= startDate) {
      onChange?.({ startDate: iso, endDate: '' });
      setActiveField('end');
      return;
    }

    onChange?.({ startDate, endDate: iso });
  };

  const days = useMemo(() => {
    const daysInMonth = new Date(year, month + 1, 0).getDate();
    const firstDayIndex = new Date(year, month, 1).getDay();
    const list = [];
    for (let i = 0; i < firstDayIndex; i++) {
      list.push({ key: `e-${i}`, empty: true });
    }
    for (let d = 1; d <= daysInMonth; d++) {
      const cellDate = new Date(year, month, d);
      cellDate.setHours(0, 0, 0, 0);
      const iso = toIsoDate(cellDate);
      const isPast = cellDate < today;
      const isDisabledCheckoutRule =
        activeField === 'end' && startDate && !endDate && iso === startDate;
      const isStart = Boolean(startDate && iso === startDate);
      const isEnd = Boolean(endDate && iso === endDate);
      const previewEnd = endDate || (activeField === 'end' && hoverIso > startDate ? hoverIso : '');
      const isInRange = Boolean(startDate && previewEnd && iso > startDate && iso < previewEnd);

      list.push({
        key: iso,
        empty: false,
        dayNum: d,
        date: cellDate,
        iso,
        isPast,
        isToday: iso === todayIso,
        isDisabledCheckoutRule,
        isStart,
        isEnd,
        isInRange,
      });
    }
    return list;
  }, [year, month, today, todayIso, startDate, endDate, activeField, hoverIso]);

  return (
    <div className="darcom-range-picker">
      {/* Top interactive trigger cards */}
      <div className="range-fields-row">
        <div
          role="button"
          tabIndex={0}
          onClick={() => setActiveField('start')}
          onKeyDown={(e) => e.key === 'Enter' && setActiveField('start')}
          className={`range-field-box ${activeField === 'start' ? 'active' : ''} ${startError ? 'has-error' : ''}`}
        >
          <span className="range-field-label">
            <i className="bi bi-calendar-event" aria-hidden="true" />
            <span>{isRtl ? 'تاريخ الوصول (Check-in)' : 'Check-in Date'} *</span>
          </span>
          <strong className="range-field-val">{formatDisplay(startDate)}</strong>
          <input
            id="co-start"
            type="date"
            min={todayIso}
            value={startDate}
            onChange={(e) => {
              const v = e.target.value;
              const nextEnd = endDate && v && endDate <= v ? '' : endDate;
              onChange?.({ startDate: v, endDate: nextEnd });
              if (v) {
                const parsed = parseIsoDate(v);
                if (parsed) setViewMonth(new Date(parsed.getFullYear(), parsed.getMonth(), 1));
                setActiveField('end');
              }
            }}
            className="range-native-input"
            aria-label={isRtl ? 'تاريخ الوصول' : 'Check-in Date'}
          />
        </div>

        <div className="range-arrow-divider" aria-hidden="true">
          <i className={`bi ${isRtl ? 'bi-arrow-left' : 'bi-arrow-right'}`} />
        </div>

        <div
          role="button"
          tabIndex={0}
          onClick={() => setActiveField('end')}
          onKeyDown={(e) => e.key === 'Enter' && setActiveField('end')}
          className={`range-field-box ${activeField === 'end' ? 'active' : ''} ${endError ? 'has-error' : ''}`}
        >
          <span className="range-field-label">
            <i className="bi bi-calendar-check" aria-hidden="true" />
            <span>{isRtl ? 'تاريخ المغادرة (Check-out)' : 'Check-out Date'} *</span>
          </span>
          <strong className="range-field-val">{formatDisplay(endDate)}</strong>
          <input
            id="co-end"
            type="date"
            min={startDate || todayIso}
            value={endDate}
            onChange={(e) => {
              const v = e.target.value;
              if (startDate && v && v <= startDate) return;
              onChange?.({ startDate, endDate: v });
              if (v) {
                const parsed = parseIsoDate(v);
                if (parsed) setViewMonth(new Date(parsed.getFullYear(), parsed.getMonth(), 1));
              }
            }}
            className="range-native-input"
            aria-label={isRtl ? 'تاريخ المغادرة' : 'Check-out Date'}
          />
        </div>
      </div>

      {(startError || endError) && (
        <div className="range-error-banner" role="alert">
          <i className="bi bi-exclamation-circle me-1" />
          <span>{startError || endError}</span>
        </div>
      )}

      {/* Clean Interactive Monthly Selector (Zero booked/occupied indicators exposed) */}
      <div className="range-calendar-card">
        <div className="range-cal-header">
          <button
            type="button"
            className="range-nav-btn"
            onClick={prevMonth}
            disabled={!canGoPrev}
            aria-label={isRtl ? 'الشهر السابق' : 'Previous month'}
          >
            <i className={`bi ${isRtl ? 'bi-chevron-right' : 'bi-chevron-left'}`} />
          </button>

          <div className="range-cal-title-wrap">
            <strong>{monthTitle}</strong>
            <small className="range-step-hint">
              {!startDate || activeField === 'start'
                ? (isRtl ? 'اختر تاريخ الوصول' : 'Select check-in date')
                : (isRtl ? 'اختر تاريخ المغادرة (بعد الوصول)' : 'Select check-out date')}
            </small>
          </div>

          <button
            type="button"
            className="range-nav-btn"
            onClick={nextMonth}
            aria-label={isRtl ? 'الشهر التالي' : 'Next month'}
          >
            <i className={`bi ${isRtl ? 'bi-chevron-left' : 'bi-chevron-right'}`} />
          </button>
        </div>

        <div className="range-cal-weekdays">
          {weekdays.map((wd) => (
            <div key={wd} className="range-wd">{wd}</div>
          ))}
        </div>

        <div className="range-cal-grid">
          {days.map((item) => {
            if (item.empty) {
              return <div key={item.key} className="range-day empty" />;
            }
            const classes = [
              'range-day',
              item.isPast ? 'past' : 'selectable',
              item.isToday ? 'today' : '',
              item.isStart ? 'selected-start' : '',
              item.isEnd ? 'selected-end' : '',
              item.isInRange ? 'in-range' : '',
            ]
              .filter(Boolean)
              .join(' ');

            return (
              <button
                key={item.key}
                type="button"
                className={classes}
                disabled={item.isPast}
                onClick={() => handleDayClick(item.date, item.iso)}
                onMouseEnter={() => setHoverIso(item.iso)}
                onMouseLeave={() => setHoverIso('')}
                aria-label={item.iso}
                aria-pressed={item.isStart || item.isEnd}
              >
                {item.dayNum}
              </button>
            );
          })}
        </div>

        <div className="range-cal-footer">
          <div className="range-nights-summary">
            {nightsCount > 0 ? (
              <span className="nights-pill">
                <i className="bi bi-moon-stars me-1" />
                {isRtl ? `مدة الإقامة المختارة: ${nightsCount} ليالٍ` : `${nightsCount} ${nightsCount === 1 ? 'night' : 'nights'} selected`}
              </span>
            ) : (
              <span className="text-muted small">
                {isRtl ? 'يرجى تحديد تاريخي الوصول والمغادرة لإرسال الطلب.' : 'Choose your desired check-in and check-out dates.'}
              </span>
            )}
          </div>
          {(startDate || endDate) && (
            <button
              type="button"
              className="btn btn-link btn-sm range-reset-btn"
              onClick={() => {
                onChange?.({ startDate: '', endDate: '' });
                setActiveField('start');
              }}
            >
              {isRtl ? 'مسح التواريخ' : 'Reset dates'}
            </button>
          )}
        </div>
      </div>
    </div>
  );
}

