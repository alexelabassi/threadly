import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '../../api/client';
import { sessionKey } from '../auth/hooks';
import { commentsApi } from './api';

export function useComments(postId: string, page: number) {
  return useQuery({
    queryKey: ['comments', postId, page],
    queryFn: () => commentsApi.list(postId, page),
    placeholderData: keepPreviousData,
  });
}

// Every comment change refreshes the discussion and counts in all post views.
export function useCommentMutation<T>(
  postId: string,
  mutationFn: (values: T) => Promise<unknown>,
  onSaved?: () => void,
) {
  const client = useQueryClient();
  return useMutation({
    mutationFn,
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ['comments', postId] }),
        client.invalidateQueries({ queryKey: ['posts'] }),
      ]);
      onSaved?.();
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401)
        void client.invalidateQueries({ queryKey: sessionKey });
    },
  });
}
