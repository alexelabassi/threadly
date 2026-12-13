import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { Flag } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { Button } from '../../../components/ui/button';
import { moderationApi } from '../api';

const schema = z.object({
  reason: z
    .string()
    .trim()
    .min(1, 'Enter a reason for reporting this comment.')
    .max(500, 'Keep the reason to 500 characters or fewer.'),
});

export function ReportComment({ postId, commentId }: { postId: string; commentId: string }) {
  const [open, setOpen] = useState(false);
  const form = useForm<z.infer<typeof schema>>({
    resolver: zodResolver(schema),
    defaultValues: { reason: '' },
  });

  function close() {
    setOpen(false);
    form.reset();
  }

  const report = useMutation({
    mutationFn: ({ reason }: z.infer<typeof schema>) =>
      moderationApi.reportComment(postId, commentId, reason),
    onSuccess: () => {
      close();
      toast.success('Report sent to the community moderators.');
    },
  });
  const reasonError = form.formState.errors.reason?.message;

  return (
    <div>
      <Button
        variant="outline"
        size="sm"
        type="button"
        aria-expanded={open}
        aria-controls={`report-comment-form-${commentId}`}
        onClick={() => {
          if (open) {
            close();
          } else {
            report.reset();
            setOpen(true);
          }
        }}
        disabled={report.isPending}
      >
        <Flag size={15} /> Report comment
      </Button>
      {open && (
        <form
          id={`report-comment-form-${commentId}`}
          className="mt-4 rounded-md border border-[var(--border)] p-4"
          noValidate
          onSubmit={form.handleSubmit((values) => report.mutate(values))}
        >
          <div className="field">
            <label htmlFor={`report-comment-reason-${commentId}`}>
              Why are you reporting this comment?
            </label>
            <textarea
              id={`report-comment-reason-${commentId}`}
              className="min-h-24!"
              rows={3}
              required
              aria-invalid={!!reasonError}
              aria-describedby={`report-comment-error-${commentId}`}
              {...form.register('reason')}
            />
            <span className="field-error" id={`report-comment-error-${commentId}`} role="alert">
              {reasonError}
            </span>
          </div>
          {report.error && (
            <p className="form-error mb-4" role="alert">
              {report.error.message}
            </p>
          )}
          <div className="flex flex-wrap justify-end gap-2">
            <Button variant="ghost" type="button" onClick={close} disabled={report.isPending}>
              Cancel
            </Button>
            <Button type="submit" disabled={report.isPending}>
              {report.isPending ? 'Sending…' : 'Submit report'}
            </Button>
          </div>
        </form>
      )}
    </div>
  );
}
