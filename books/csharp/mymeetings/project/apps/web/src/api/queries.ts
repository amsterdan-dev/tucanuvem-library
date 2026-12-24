import { createServerFn } from '@tanstack/solid-start'
import { getRequestHeader, setResponseHeader } from '@tanstack/solid-start/server'
import { backendOrigin } from './backend.server'
import {
  getAuthenticatedUser,
  getAuthenticatedUserPermissions,
  getCountries,
  getMeetingGroup,
  getMeetingGroups,
  getMyProposals,
  getProposalsForReview,
} from './generated'
import { ApiError } from './http'

function requestOptions() {
  setResponseHeader('Cache-Control', 'private, no-store')
  const cookie = getRequestHeader('cookie')
  return { backend: backendOrigin().origin, headers: cookie ? { cookie } : undefined }
}

export const loadSession = createServerFn({ method: 'GET' }).handler(async () => {
  try {
    const options = requestOptions()
    const { data: user } = await getAuthenticatedUser(options)
    const { data: permissions } = await getAuthenticatedUserPermissions(options)
    const codes = new Set(permissions.map(permission => permission.code))

    return {
      name: user.name ?? 'Minha conta',
      canBrowse: codes.has('GetAllMeetingGroups'),
      canPropose: codes.has('ProposeMeetingGroup'),
      canReview: codes.has('AcceptMeetingGroupProposal'),
    }
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) return null
    throw error
  }
})

export const loadGroups = createServerFn({ method: 'GET' })
  .handler(async () => (await getMeetingGroups(requestOptions())).data)

export const loadGroup = createServerFn({ method: 'GET' })
  .validator((id: string) => id)
  .handler(async ({ data }) => {
    try {
      const response = await getMeetingGroup(data, requestOptions())
      if (response.status !== 200) throw new ApiError(response.status)
      return response.data
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null
      throw error
    }
  })

export const loadCountries = createServerFn({ method: 'GET' })
  .handler(async () => {
    const response = await getCountries(undefined, requestOptions())
    if (response.status !== 200) throw new ApiError(response.status)
    return response.data
  })

export const loadMyProposals = createServerFn({ method: 'GET' })
  .handler(async () => (await getMyProposals(requestOptions())).data)

export const loadReviewQueue = createServerFn({ method: 'GET' }).handler(async () => {
  try {
    return (await getProposalsForReview(requestOptions())).data
  } catch (error) {
    if (error instanceof ApiError && error.status === 403) return null
    throw error
  }
})
