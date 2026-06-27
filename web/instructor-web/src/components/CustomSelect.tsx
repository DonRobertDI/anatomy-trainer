import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ChevronDown, Check } from 'lucide-react';
import { cn } from '../lib/utils';

export type CustomSelectOption = {
  value: string;
  label: string;
  disabled?: boolean;
};

type ThemeMode = 'light' | 'dark';

type CustomSelectProps = {
  value: string;
  onChange: (value: string) => void;
  options: CustomSelectOption[];
  placeholder?: string;
  disabled?: boolean;
  icon?: ReactNode;
  className?: string;
};

export default function CustomSelect({
  value,
  onChange,
  options,
  placeholder = 'Select an option',
  disabled = false,
  icon,
  className,
}: CustomSelectProps) {
  const [open, setOpen] = useState(false);
  const [theme, setTheme] = useState<ThemeMode>('dark');
  const rootRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const syncTheme = () => {
      const currentTheme =
        (document.documentElement.getAttribute('data-theme') as ThemeMode) || 'dark';
      setTheme(currentTheme);
    };

    syncTheme();

    const observer = new MutationObserver(syncTheme);
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });

    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (!rootRef.current) return;
      if (!rootRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    };

    const handleEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };

    document.addEventListener('mousedown', handleClickOutside);
    document.addEventListener('keydown', handleEscape);

    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleEscape);
    };
  }, []);

  const selectedOption = useMemo(
    () => options.find((option) => option.value === value),
    [options, value]
  );

  const isDark = theme === 'dark';

  return (
    <div ref={rootRef} className={cn('relative', className)}>
      <button
        type="button"
        disabled={disabled}
        onClick={() => setOpen((prev) => !prev)}
        className={cn(
          'flex w-full items-center gap-2 rounded-2xl px-4 py-3 text-left text-sm font-medium transition-all',
          isDark
            ? 'border border-white/10 bg-white/5 text-slate-200 hover:bg-white/10'
            : 'border border-gray-200 bg-white text-gray-700 hover:bg-gray-50',
          disabled && 'cursor-not-allowed opacity-60'
        )}
      >
        {icon ? (
          <span className={cn(isDark ? 'text-slate-500' : 'text-gray-400')}>{icon}</span>
        ) : null}

        <span className="flex-1 truncate">
          {selectedOption ? selectedOption.label : placeholder}
        </span>

        <ChevronDown
          className={cn(
            'h-4 w-4 shrink-0 transition-transform',
            isDark ? 'text-slate-500' : 'text-gray-400',
            open && 'rotate-180'
          )}
        />
      </button>

      {open && !disabled && (
        <div
          className={cn(
            'absolute z-50 mt-2 max-h-64 w-full overflow-auto rounded-2xl border p-2 shadow-2xl',
            isDark
              ? 'border-white/10 bg-slate-900 shadow-black/40'
              : 'border-gray-200 bg-white shadow-gray-200/60'
          )}
        >
          {options.length > 0 ? (
            options.map((option) => {
              const isSelected = option.value === value;

              return (
                <button
                  key={option.value}
                  type="button"
                  disabled={option.disabled}
                  onClick={() => {
                    if (option.disabled) return;
                    onChange(option.value);
                    setOpen(false);
                  }}
                  className={cn(
                    'flex w-full items-center justify-between rounded-xl px-3 py-2 text-sm transition',
                    isDark
                      ? 'text-slate-200 hover:bg-white/10'
                      : 'text-gray-700 hover:bg-gray-100',
                    isSelected &&
                      (isDark
                        ? 'bg-violet-500/15 text-violet-300'
                        : 'bg-indigo-50 text-indigo-600'),
                    option.disabled && 'cursor-not-allowed opacity-50'
                  )}
                >
                  <span className="truncate">{option.label}</span>
                  {isSelected ? <Check className="h-4 w-4" /> : null}
                </button>
              );
            })
          ) : (
            <div
              className={cn(
                'px-3 py-2 text-sm',
                isDark ? 'text-slate-500' : 'text-gray-400'
              )}
            >
              No options available
            </div>
          )}
        </div>
      )}
    </div>
  );
}