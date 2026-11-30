import { useEffect, useState } from 'react'
import './App.css'
import { fetchSessions } from './data/sessionsApi'
import Sidebar from './components/Sidebar'
import SessionsList from './pages/SessionsList'
import SessionResults from './pages/SessionResults'

function App() {
  const [sessions, setSessions] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)
  // null = show the sessions list; an ID = show that session's results
  const [selectedSessionId, setSelectedSessionId] = useState(null)

  useEffect(() => {
    fetchSessions()
      .then(setSessions)
      .catch((err) => {
        console.error(err)
        setError('Could not load sessions. Check the connection and try again.')
      })
      .finally(() => setLoading(false))
  }, [])

  const selectedSession = sessions.find((s) => s.sessionId === selectedSessionId)

  let page
  if (loading) {
    page = <p className="empty">Loading sessions…</p>
  } else if (error) {
    page = <p className="empty">{error}</p>
  } else if (selectedSession) {
    page = <SessionResults session={selectedSession} onBack={() => setSelectedSessionId(null)} />
  } else {
    page = <SessionsList sessions={sessions} onSelect={setSelectedSessionId} />
  }

  return (
    <div className="layout">
      <Sidebar onSessionsClick={() => setSelectedSessionId(null)} />
      <main className="content">{page}</main>
    </div>
  )
}

export default App