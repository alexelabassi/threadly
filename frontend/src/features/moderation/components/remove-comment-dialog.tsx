import * as AlertDialog from '@radix-ui/react-alert-dialog';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Trash2 } from 'lucide-react';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '../../../components/ui/button';
import { commentReportsKey, moderationApi, type CommentReport } from '../api';

export function RemoveCommentDialog({
  communityId,
  report,
}: {
  communityId: string;
  report: CommentReport;
}) {
  const client = useQueryClient();
  const [open, setOpen] = useState(false);
  const removal = useMutation({
    mutationFn: () => moderationApi.removeComment(communityId, report.commentId),
    onSuccess: async () => {
      setOpen(false);
      toast.success('Comment removed.');
      await Promise.all([
        client.invalidateQueries({ queryKey: ['comments', report.postId] }),
        client.invalidateQueries({ queryKey: ['posts'] }),
        client.invalidateQueries({ queryKey: commentReportsKey(communityId) }),
      ]);
    },
    onError: () => {
      void client.invalidateQueries({ queryKey: commentReportsKey(communityId) });
    },
  });

  return (
    <AlertDialog.Root
      open={open}
      onOpenChange={(value) => {
        if (removal.isPending) return;
        if (value) removal.reset();
        setOpen(value);
      }}
    >
      <AlertDialog.Trigger asChild>
        <Button variant="outline" size="sm" className="delete-trigger">
          <Trash2 size={15} /> Remove comment
        </Button>
      </AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="dialog-overlay" />
        <AlertDialog.Content className="dialog-content [overflow-wrap:anywhere]">
          <AlertDialog.Title>Remove this comment?</AlertDialog.Title>
          <AlertDialog.Description>
            This permanently deletes the comment and removes its reports from the queue.
          </AlertDialog.Description>
          {removal.error && (
            <p className="form-error mt-4" role="alert">
              {removal.error.message}
            </p>
          )}
          <div className="dialog-actions">
            <AlertDialog.Cancel asChild>
              <Button variant="outline" disabled={removal.isPending}>
                Cancel
              </Button>
            </AlertDialog.Cancel>
            <Button
              variant="destructive"
              disabled={removal.isPending}
              onClick={() => removal.mutate()}
            >
              {removal.isPending ? 'Removing…' : 'Remove comment'}
            </Button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  );
}
