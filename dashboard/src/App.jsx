import { useState } from 'react'
import './App.css'
import sessions from './data/mockSessions.json'
import Sidebar from './components/Sidebar'
import SessionsList from './pages/SessionsList'
import SessionResults from './pages/SessionResults'

function App() {
  // null = show the sessions list; an ID = show that session's results
  const [selectedSessionId, setSelectedSessionId] = useState(null)
  const selectedSession = sessions.find((s) => s.sessionId === selectedSessionId)

  return (
    <div className="layout">
      <Sidebar onSessionsClick={() => setSelectedSessionId(null)} />
      <main className="content">
        {selectedSession ? (
          <SessionResults session={selectedSession} onBack={() => setSelectedSessionId(null)} />
        ) : (
          <SessionsList sessions={sessions} onSelect={setSelectedSessionId} />
        )}
      </main>
    </div>
  )
}

export default App