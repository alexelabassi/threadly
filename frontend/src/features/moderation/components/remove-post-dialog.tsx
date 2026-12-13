import * as AlertDialog from '@radix-ui/react-alert-dialog';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Trash2 } from 'lucide-react';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '../../../components/ui/button';
import { commentReportsKey, moderationApi, reportsKey } from '../api';

export function RemovePostDialog({
  communityId,
  postId,
  title,
  onRemoved,
}: {
  communityId: string;
  postId: string;
  title: string;
  onRemoved?: () => void;
}) {
  const client = useQueryClient();
  const [open, setOpen] = useState(false);
  const removal = useMutation({
    mutationFn: () => moderationApi.removePost(communityId, postId),
    onSuccess: async () => {
      setOpen(false);
      toast.success('Post removed.');
      onRemoved?.();
      await Promise.all([
        client.invalidateQueries({ queryKey: ['posts', 'detail', postId] }),
        client.invalidateQueries({ queryKey: ['posts', 'list'] }),
        client.invalidateQueries({ queryKey: ['user'] }),
        client.invalidateQueries({ queryKey: reportsKey(communityId) }),
        client.invalidateQueries({ queryKey: commentReportsKey(communityId) }),
      ]);
    },
    onError: () => {
      void client.invalidateQueries({ queryKey: reportsKey(communityId) });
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
          <Trash2 size={15} /> Remove post
        </Button>
      </AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="dialog-overlay" />
        <AlertDialog.Content className="dialog-content [overflow-wrap:anywhere]">
          <AlertDialog.Title>Remove this post?</AlertDialog.Title>
          <AlertDialog.Description>
            “{title}” will be hidden from public view and its reports will leave the queue.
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
              {removal.isPending ? 'Removing…' : 'Remove post'}
            </Button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  );
}
