// A labelled input with its own red line. useId ties label, input and error together for screen readers.
import { useId } from 'react';

export default function Field({ label, error, hint, ...input }) {
  const id = useId();
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input id={id} aria-invalid={Boolean(error)} aria-describedby={`${id}-t`} {...input} />
      <small id={`${id}-t`} className={error ? 'bad' : 'soft'}>{error ?? hint}</small>
    </div>
  );
}
