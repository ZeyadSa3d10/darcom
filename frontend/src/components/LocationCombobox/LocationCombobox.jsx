import { useEffect, useId, useMemo, useRef, useState } from 'react';
import { useSettings } from '../../context/SettingsContext.jsx';
import './LocationCombobox.css';

/**
 * Searchable combobox that supports selecting a catalog item by ID
 * OR freely typing a manual name without auto-creating DB catalog records.
 *
 * Props:
 * - id: HTML id for input & label
 * - options: Array<{ id, name, nameAr? }>
 * - selectedId: number|string|null
 * - manualText: string
 * - onChange: ({ id: number|null, manualText: string, item?: object }) => void
 * - placeholder, disabled, allowManual (default true), emptyHint, manualBadgeText
 */
export default function LocationCombobox({
  id,
  options = [],
  selectedId = '',
  manualText = '',
  onChange,
  placeholder = '',
  disabled = false,
  allowManual = true,
  emptyHint = '',
  ariaLabel = '',
  invalid = false,
}) {
  const { isRtl } = useSettings();
  const listId = useId();
  const wrapRef = useRef(null);

  const selectedOption = useMemo(() => {
    if (!selectedId) return null;
    return options.find((o) => String(o.id) === String(selectedId)) || null;
  }, [options, selectedId]);

  const formatLabel = (item) => {
    if (!item) return '';
    if (isRtl) return item.nameAr || item.name || '';
    return item.name || item.nameAr || '';
  };

  const derivedValue = selectedOption
    ? formatLabel(selectedOption)
    : manualText || '';

  const [inputValue, setInputValue] = useState(derivedValue);
  const [open, setOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);

  useEffect(() => {
    setInputValue(derivedValue);
  }, [derivedValue]);

  useEffect(() => {
    const onDocMouseDown = (e) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', onDocMouseDown);
    return () => document.removeEventListener('mousedown', onDocMouseDown);
  }, []);

  const filtered = useMemo(() => {
    const term = inputValue.trim().toLowerCase();
    if (!term || (selectedOption && term === formatLabel(selectedOption).toLowerCase())) {
      return options;
    }
    return options.filter(
      (o) =>
        (o.name && o.name.toLowerCase().includes(term)) ||
        (o.nameAr && o.nameAr.toLowerCase().includes(term))
    );
  }, [options, inputValue, selectedOption, isRtl]);

  const exactMatch = useMemo(() => {
    const term = inputValue.trim().toLowerCase();
    if (!term) return null;
    return options.find(
      (o) =>
        (o.name && o.name.toLowerCase() === term) ||
        (o.nameAr && o.nameAr.toLowerCase() === term)
    ) || null;
  }, [options, inputValue]);

  const handleInputChange = (e) => {
    const val = e.target.value;
    setInputValue(val);
    setOpen(true);
    setActiveIndex(-1);

    const trimmed = val.trim().toLowerCase();
    if (!trimmed) {
      onChange?.({ id: null, manualText: '' });
      return;
    }

    const match = options.find(
      (o) =>
        (o.name && o.name.toLowerCase() === trimmed) ||
        (o.nameAr && o.nameAr.toLowerCase() === trimmed)
    );

    if (match) {
      onChange?.({ id: match.id, manualText: '', item: match });
    } else if (allowManual) {
      onChange?.({ id: null, manualText: val });
    } else {
      onChange?.({ id: null, manualText: '' });
    }
  };

  const selectCatalogOption = (opt) => {
    setInputValue(formatLabel(opt));
    setOpen(false);
    setActiveIndex(-1);
    onChange?.({ id: opt.id, manualText: '', item: opt });
  };

  const selectManualValue = () => {
    const cleaned = inputValue.trim();
    setInputValue(cleaned);
    setOpen(false);
    setActiveIndex(-1);
    onChange?.({ id: null, manualText: cleaned });
  };

  const clearSelection = () => {
    setInputValue('');
    setOpen(false);
    setActiveIndex(-1);
    onChange?.({ id: null, manualText: '' });
  };

  const showManualOption =
    allowManual && inputValue.trim().length > 0 && !exactMatch;

  const isManualActive = !selectedId && Boolean(inputValue.trim());

  const handleKeyDown = (e) => {
    const total = filtered.length + (showManualOption ? 1 : 0);
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      if (!open) setOpen(true);
      setActiveIndex((prev) => (total > 0 ? (prev + 1) % total : -1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setActiveIndex((prev) => (total > 0 ? (prev - 1 + total) % total : -1));
    } else if (e.key === 'Enter' && open) {
      if (activeIndex >= 0 && activeIndex < filtered.length) {
        e.preventDefault();
        selectCatalogOption(filtered[activeIndex]);
      } else if (showManualOption && activeIndex === filtered.length) {
        e.preventDefault();
        selectManualValue();
      } else {
        setOpen(false);
      }
    } else if (e.key === 'Escape') {
      setOpen(false);
    }
  };

  return (
    <div className={`loc-combo ${isManualActive ? 'is-manual' : ''} ${disabled ? 'is-disabled' : ''}`} ref={wrapRef}>
      <div className="loc-combo-input-wrap">
        <input
          id={id}
          type="text"
          role="combobox"
          aria-expanded={open}
          aria-controls={listId}
          aria-label={ariaLabel}
          aria-autocomplete="list"
          className={`form-control loc-combo-input ${invalid ? 'is-invalid' : ''}`}
          value={inputValue}
          onChange={handleInputChange}
          onFocus={() => !disabled && setOpen(true)}
          onKeyDown={handleKeyDown}
          placeholder={placeholder}
          disabled={disabled}
          autoComplete="off"
        />
        <div className="loc-combo-actions">
          {isManualActive && (
            <span className="loc-combo-mode-pill" title={isRtl ? 'إدخال يدوي مخصص' : 'Custom manual entry'}>
              {isRtl ? 'يدوي' : 'Custom'}
            </span>
          )}
          {inputValue && !disabled && (
            <button
              type="button"
              className="loc-combo-clear"
              onClick={clearSelection}
              aria-label={isRtl ? 'مسح الاختيار' : 'Clear selection'}
            >
              <i className="bi bi-x" />
            </button>
          )}
          <button
            type="button"
            className="loc-combo-chevron"
            onClick={() => !disabled && setOpen((v) => !v)}
            tabIndex={-1}
            aria-label={isRtl ? 'فتح القائمة' : 'Toggle options'}
          >
            <i className={`bi bi-chevron-${open ? 'up' : 'down'}`} />
          </button>
        </div>
      </div>

      {open && !disabled && (
        <ul id={listId} role="listbox" className="loc-combo-dropdown">
          {filtered.length > 0 ? (
            filtered.map((opt, idx) => {
              const label = formatLabel(opt);
              const secondary = isRtl
                ? (opt.name && opt.name !== label ? opt.name : '')
                : (opt.nameAr && opt.nameAr !== label ? opt.nameAr : '');
              const selected = String(opt.id) === String(selectedId);
              return (
                <li
                  key={opt.id}
                  role="option"
                  aria-selected={selected}
                  className={`loc-combo-option ${selected ? 'selected' : ''} ${activeIndex === idx ? 'highlighted' : ''}`}
                  onMouseDown={(e) => {
                    e.preventDefault();
                    selectCatalogOption(opt);
                  }}
                >
                  <span className="loc-option-main">
                    <i className="bi bi-geo-alt text-gold" aria-hidden="true" />
                    <span>{label}</span>
                  </span>
                  {secondary && <span className="loc-option-sub">{secondary}</span>}
                </li>
              );
            })
          ) : (
            <li className="loc-combo-empty">
              {emptyHint || (isRtl ? 'لا توجد اقتراحات مطابقة في القائمة — يمكنك الكتابة مباشرة.' : 'No matching suggestions — type directly to enter manually.')}
            </li>
          )}

          {showManualOption && (
            <li
              role="option"
              aria-selected={isManualActive}
              className={`loc-combo-option manual-choice ${activeIndex === filtered.length ? 'highlighted' : ''}`}
              onMouseDown={(e) => {
                e.preventDefault();
                selectManualValue();
              }}
            >
              <span className="loc-option-main">
                <i className="bi bi-plus-circle-fill" aria-hidden="true" />
                <span>
                  {isRtl
                    ? `استخدام الإدخال اليدوي: "${inputValue.trim()}"`
                    : `Use manual entry: "${inputValue.trim()}"`}
                </span>
              </span>
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

