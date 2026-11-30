import { describe, it, expect } from 'vitest'
import {
  formatDateTime,
  formatDuration,
  formatSeconds,
  formatPercent,
  getAttempts,
  summarizeAttempts,
} from './format'
import sessions from '../data/mockSessions.json'

// Session 1 is the example session from the Data Contract.
const contractSession = sessions[0]

describe('formatDateTime', () => {
  it('converts UTC to Riyadh time (UTC+3)', () => {
    expect(formatDateTime('2026-12-01T10:15:00Z')).toBe('1 Dec 2026, 1:15 PM')
  })

  it('shows morning times with AM', () => {
    expect(formatDateTime('2026-12-01T05:40:00Z')).toBe('1 Dec 2026, 8:40 AM')
  })

  it('moves to the next day when Riyadh time passes midnight', () => {
    expect(formatDateTime('2026-11-30T22:30:00Z')).toBe('1 Dec 2026, 1:30 AM')
  })

  it('shows a dash when the time is missing', () => {
    expect(formatDateTime(null)).toBe('—')
  })
})

describe('formatDuration', () => {
  it('shows minutes and seconds', () => {
    expect(formatDuration('2026-12-01T10:15:00Z', '2026-12-01T10:17:10Z')).toBe('2m 10s')
  })

  it('pads single-digit seconds', () => {
    expect(formatDuration('2026-12-01T08:40:00Z', '2026-12-01T08:43:05Z')).toBe('3m 05s')
  })

  it('shows only seconds under one minute', () => {
    expect(formatDuration('2026-12-01T10:15:00Z', '2026-12-01T10:15:45Z')).toBe('45s')
  })

  it('shows a dash when the end time is missing', () => {
    expect(formatDuration('2026-12-01T10:15:00Z', null)).toBe('—')
  })
})

describe('formatSeconds', () => {
  it('shows one decimal place', () => {
    expect(formatSeconds(8.4)).toBe('8.4 s')
    expect(formatSeconds(22)).toBe('22.0 s')
  })

  it('shows a dash for null, never 0', () => {
    expect(formatSeconds(null)).toBe('—')
  })
})

describe('formatPercent', () => {
  it('converts a 0–1 ratio to a whole percentage', () => {
    expect(formatPercent(0.92)).toBe('92%')
    expect(formatPercent(0.6233)).toBe('62%')
  })

  it('handles the limits 0 and 1', () => {
    expect(formatPercent(0)).toBe('0%')
    expect(formatPercent(1)).toBe('100%')
  })

  it('shows a dash for null, never 0%', () => {
    expect(formatPercent(null)).toBe('—')
  })
})

describe('getAttempts', () => {
  it('returns all attempts of a session in order', () => {
    const attempts = getAttempts(contractSession)
    expect(attempts).toHaveLength(3)
    expect(attempts.map((a) => a.attemptNumber)).toEqual([1, 2, 3])
  })
})

describe('summarizeAttempts', () => {
  it('matches the expected summary of the Data Contract example', () => {
    const summary = summarizeAttempts(getAttempts(contractSession))
    expect(summary.total).toBe(3)
    expect(summary.successful).toBe(1)
    expect(formatPercent(summary.averageAccuracy)).toBe('62%')
    expect(formatSeconds(summary.averageCompletionTime)).toBe('15.2 s')
  })

  it('ignores null accuracy and incomplete attempts in the averages', () => {
    const attempts = [
      { completed: true, completionTimeSec: 10, accuracy: 0.8, successful: true },
      { completed: false, completionTimeSec: null, accuracy: null, successful: false },
    ]
    const summary = summarizeAttempts(attempts)
    expect(summary.averageAccuracy).toBe(0.8)
    expect(summary.averageCompletionTime).toBe(10)
  })

  it('returns null averages when there are no attempts', () => {
    const summary = summarizeAttempts([])
    expect(summary.total).toBe(0)
    expect(summary.successful).toBe(0)
    expect(summary.averageAccuracy).toBeNull()
    expect(summary.averageCompletionTime).toBeNull()
  })
})