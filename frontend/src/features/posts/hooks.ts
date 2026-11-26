import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { postsApi } from './api';

export function usePosts(page: number, username?: string, communityId?: string) {
  return useQuery({
    queryKey: ['posts', 'list', { username, communityId, page }],
    queryFn: () => postsApi.list(page, username, communityId),
    placeholderData: keepPreviousData,
  });
}
export function usePost(id?: string) {
  return useQuery({
    queryKey: ['posts', 'detail', id],
    queryFn: () => postsApi.get(id!),
    enabled: !!id,
    retry: false,
  });
}
