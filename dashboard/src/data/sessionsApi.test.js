import { describe, it, expect } from 'vitest'
import { toIso, nestSessions } from './sessionsApi'

describe('toIso', () => {
  it('converts a Firestore Timestamp to ISO text', () => {
    const timestamp = { toDate: () => new Date('2026-12-01T10:15:00Z') }
    expect(toIso(timestamp)).toBe('2026-12-01T10:15:00.000Z')
  })

  it('keeps ISO text and null as they are', () => {
    expect(toIso('2026-12-01T10:15:00Z')).toBe('2026-12-01T10:15:00Z')
    expect(toIso(null)).toBeNull()
  })
})

describe('nestSessions', () => {
  it('links tasks to sessions and attempts to tasks, in order', () => {
    const sessions = [{ sessionId: 's1' }, { sessionId: 's2' }]
    const tasks = [{ taskId: 't1', sessionId: 's1', startTime: '2026-12-01T10:15:20Z' }]
    const attempts = [
      { attemptId: 'a2', taskId: 't1', attemptNumber: 2 },
      { attemptId: 'a1', taskId: 't1', attemptNumber: 1 },
    ]
    const result = nestSessions(sessions, tasks, attempts)
    expect(result[0].tasks).toHaveLength(1)
    expect(result[0].tasks[0].attempts.map((a) => a.attemptId)).toEqual(['a1', 'a2'])
    expect(result[1].tasks).toHaveLength(0)
  })
})