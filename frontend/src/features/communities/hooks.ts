import { useQuery } from '@tanstack/react-query';
import { useSession } from '../auth/hooks';
import { communitiesApi } from './api';

export const communityListKey = ['communities', 'list'] as const;
export const communityDetailKey = (id?: string) => ['communities', 'detail', id] as const;

export function useCommunities(search: string) {
  const { data: user } = useSession();
  return useQuery({
    queryKey: [...communityListKey, search, user?.id],
    queryFn: () => communitiesApi.list(search),
  });
}

export function useCommunity(id?: string) {
  const { data: user } = useSession();
  return useQuery({
    queryKey: [...communityDetailKey(id), user?.id],
    queryFn: () => communitiesApi.get(id!),
    enabled: !!id,
    retry: false,
  });
}
