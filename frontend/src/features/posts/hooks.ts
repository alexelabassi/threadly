import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { postsApi } from './api';

export function usePosts(
  page: number,
  username?: string,
  communityId?: string,
  joinedUserId?: string,
) {
  return useQuery({
    queryKey: ['posts', 'list', { username, communityId, page, joinedUserId }],
    queryFn: () => postsApi.list(page, username, communityId, joinedUserId),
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
