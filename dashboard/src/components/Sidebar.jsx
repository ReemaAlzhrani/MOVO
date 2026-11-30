// Left sidebar: logo and the only page of Sprint 1 (Sessions).
function Sidebar({ onSessionsClick }) {
  return (
    <aside className="sidebar">
      <div className="logo">
        MOVO<span className="logo-dot" />
      </div>
      <button className="nav-item active" onClick={onSessionsClick}>
        Sessions
      </button>
    </aside>
  )
}

export default Sidebar