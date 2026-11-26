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
    .min(1, 'Enter a reason for reporting this post.')
    .max(500, 'Keep the reason to 500 characters or fewer.'),
});

export function ReportPost({ postId }: { postId: string }) {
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
    mutationFn: ({ reason }: z.infer<typeof schema>) => moderationApi.report(postId, reason),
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
        aria-controls="report-post-form"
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
        <Flag size={15} /> Report post
      </Button>
      {open && (
        <form
          id="report-post-form"
          className="mt-4 rounded-md border border-[var(--border)] p-4"
          noValidate
          onSubmit={form.handleSubmit((values) => report.mutate(values))}
        >
          <div className="field">
            <label htmlFor="report-reason">Why are you reporting this post?</label>
            <textarea
              id="report-reason"
              className="min-h-24!"
              rows={3}
              required
              aria-invalid={!!reasonError}
              aria-describedby="report-reason-error"
              {...form.register('reason')}
            />
            <span className="field-error" id="report-reason-error" role="alert">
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
