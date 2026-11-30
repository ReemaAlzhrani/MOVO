import './App.css'
import sessions from './data/mockSessions.json'

function App() {
  return (
    <div style={{ padding: 32 }}>
      <h1>MOVO Dashboard</h1>
      <p>Sessions loaded: {sessions.length}</p>
    </div>
  )
}

export default App