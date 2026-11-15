import { api } from './api'
import type { StudentLeaderGroup, TopicStudentSupervisor } from '../types/studentTopic'

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function asGroups(value: unknown): StudentLeaderGroup[] {
  if (!Array.isArray(value) || !value.every(item => isRecord(item)
    && typeof item.maNhom === 'number' && typeof item.maDot === 'number'
    && typeof item.tenDot === 'string' && typeof item.duDieuKien === 'boolean'
    && Array.isArray(item.lyDoChuaDuDieuKien))) {
    throw new Error('Máy chủ trả về danh sách nhóm không hợp lệ.')
  }
  return value as StudentLeaderGroup[]
}

function asSupervisors(value: unknown): TopicStudentSupervisor[] {
  if (!Array.isArray(value) || !value.every(item => isRecord(item)
    && typeof item.ma === 'number' && typeof item.hoTen === 'string')) {
    throw new Error('Máy chủ trả về danh sách giảng viên không hợp lệ.')
  }
  return value as TopicStudentSupervisor[]
}

export const studentGroupService = {
  getLeaderGroups: async () => asGroups((await api.get<unknown>('/groups/leader')).data),
  getSupervisors: async () => asSupervisors((await api.get<unknown>('/groups/leader/supervisors')).data),
}
