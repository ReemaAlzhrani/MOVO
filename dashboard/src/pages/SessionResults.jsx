import {
  formatDateTime,
  formatDuration,
  formatPercent,
  formatSeconds,
  getAttempts,
  summarizeAttempts,
} from '../utils/format'

const EXERCISE_NAMES = {
  APPLE_PICKING: 'Apple Picking',
}

// ✓ in navy for true, ✗ in grey for false (no red, to avoid a failure tone)
function Mark({ value }) {
  return value ? <span className="yes">✓</span> : <span className="no">✗</span>
}

// Screen 2: summary cards and the attempts table of one session (FR-23).
function SessionResults({ session, onBack }) {
  const attempts = getAttempts(session)
  const summary = summarizeAttempts(attempts)
  const level = session.tasks[0]?.levelNumber

  const cards = [
    { label: 'Attempts', value: summary.total },
    { label: 'Successful attempts', value: summary.successful },
    { label: 'Average accuracy', value: formatPercent(summary.averageAccuracy) },
    { label: 'Average completion time', value: formatSeconds(summary.averageCompletionTime) },
  ]

  return (
    <>
      <button className="back-link" onClick={onBack}>
        ← Sessions
      </button>
      <h1>Session results – {session.childId}</h1>
      <p className="subtitle">
        {EXERCISE_NAMES[session.exerciseId] ?? session.exerciseId}
        {level ? ` · Level ${level}` : ''} · {formatDateTime(session.startTime)} · Duration{' '}
        {formatDuration(session.startTime, session.endTime)}
      </p>

      <div className="cards">
        {cards.map((card) => (
          <div className="card" key={card.label}>
            <div className="card-label">{card.label}</div>
            <div className="card-value">{card.value}</div>
          </div>
        ))}
      </div>

      <h2 className="section-title">Attempts</h2>
      {attempts.length === 0 ? (
        <p className="empty">No attempts recorded in this session.</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>#</th>
              <th>Completed</th>
              <th>Completion time</th>
              <th>Accuracy</th>
              <th>Movement correct</th>
              <th>Successful</th>
            </tr>
          </thead>
          <tbody>
            {attempts.map((attempt) => (
              <tr key={attempt.attemptId}>
                <td>{attempt.attemptNumber}</td>
                <td><Mark value={attempt.completed} /></td>
                <td>{formatSeconds(attempt.completionTimeSec)}</td>
                <td>{formatPercent(attempt.accuracy)}</td>
                <td><Mark value={attempt.movementCorrect} /></td>
                <td><Mark value={attempt.successful} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <p className="note">An attempt is successful when it is completed with the correct movement.</p>
    </>
  )
}

export default SessionResults