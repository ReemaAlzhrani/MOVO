// Display rules from the MOVO Sprint 1 Data Contract (v0.1).

const EMPTY = '—'

// "2026-12-01T10:15:00Z" -> "1 Dec 2026, 1:15 PM" (Riyadh time, UTC+3)
export function formatDateTime(isoString) {
  if (!isoString) return EMPTY
  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: 'Asia/Riyadh',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
    hour12: true,
  }).formatToParts(new Date(isoString))
  const get = (type) => parts.find((p) => p.type === type).value
  return `${get('day')} ${get('month')} ${get('year')}, ${get('hour')}:${get('minute')} ${get('dayPeriod')}`
}

// start and end times -> "2m 10s"
export function formatDuration(startIso, endIso) {
  if (!startIso || !endIso) return EMPTY
  const totalSec = Math.round((new Date(endIso) - new Date(startIso)) / 1000)
  const minutes = Math.floor(totalSec / 60)
  const seconds = String(totalSec % 60).padStart(2, '0')
  return minutes > 0 ? `${minutes}m ${seconds}s` : `${totalSec}s`
}

// 8.4 -> "8.4 s", null -> "—"
export function formatSeconds(value) {
  if (value === null || value === undefined) return EMPTY
  return `${value.toFixed(1)} s`
}

// 0.92 -> "92%", null -> "—"
export function formatPercent(ratio) {
  if (ratio === null || ratio === undefined) return EMPTY
  return `${Math.round(ratio * 100)}%`
}

// All attempts of a session, across its tasks
export function getAttempts(session) {
  return session.tasks.flatMap((task) => task.attempts)
}

// Summary cards of the session results page
export function summarizeAttempts(attempts) {
  const average = (values) =>
    values.length === 0 ? null : values.reduce((a, b) => a + b, 0) / values.length

  const accuracies = attempts.map((a) => a.accuracy).filter((v) => v !== null)
  const times = attempts
    .filter((a) => a.completed && a.completionTimeSec !== null)
    .map((a) => a.completionTimeSec)

  return {
    total: attempts.length,
    successful: attempts.filter((a) => a.successful).length,
    averageAccuracy: average(accuracies),
    averageCompletionTime: average(times),
  }
}