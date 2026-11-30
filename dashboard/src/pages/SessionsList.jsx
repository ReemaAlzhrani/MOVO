import { formatDateTime, formatDuration, getAttempts } from '../utils/format'

// Exercise codes from the data contract, shown as readable names.
const EXERCISE_NAMES = {
  APPLE_PICKING: 'Apple Picking',
}

// Status values from the data contract, shown as readable words.
const STATUS_NAMES = {
  NOT_STARTED: 'Not started',
  ACTIVE: 'Active',
  PAUSED: 'Paused',
  DISCONNECTED: 'Disconnected',
  ENDED: 'Ended',
}

// Screen 1: one row per session, newest first. Clicking a row opens its results.
function SessionsList({ sessions, onSelect }) {
  const sorted = [...sessions].sort(
    (a, b) => new Date(b.startTime) - new Date(a.startTime),
  )

  return (
    <>
      <h1>Sessions</h1>

      {sorted.length === 0 ? (
        <p className="empty">No sessions recorded yet.</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>Child code</th>
              <th>Exercise</th>
              <th>Date &amp; time</th>
              <th>Duration</th>
              <th>Attempts</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {sorted.map((session) => (
              <tr
                key={session.sessionId}
                className="clickable"
                onClick={() => onSelect(session.sessionId)}
              >
                <td>{session.childId}</td>
                <td>{EXERCISE_NAMES[session.exerciseId] ?? session.exerciseId}</td>
                <td>{formatDateTime(session.startTime)}</td>
                <td>{formatDuration(session.startTime, session.endTime)}</td>
                <td>{getAttempts(session).length}</td>
                <td>{STATUS_NAMES[session.status] ?? session.status}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

export default SessionsList