// Reads session data from Firestore (read-only) and returns it in the same
// nested shape as the Data Contract payload: sessions -> tasks -> attempts.
import { collection, getDocsFromServer } from 'firebase/firestore'
import { db } from '../firebase'
import mockSessions from './mockSessions.json'

// Firestore stores times as Timestamp objects; the pages expect ISO text.
export function toIso(value) {
  if (value && typeof value.toDate === 'function') {
    return value.toDate().toISOString()
  }
  return value ?? null
}

const TIME_FIELDS = ['startTime', 'endTime']

function withIsoTimes(record) {
  const copy = { ...record }
  for (const field of TIME_FIELDS) copy[field] = toIso(copy[field])
  return copy
}

// Reads from the server only, so a lost connection shows an error
// instead of an empty list from the local cache.
async function readCollection(name) {
  const snapshot = await getDocsFromServer(collection(db, name))
  return snapshot.docs.map((doc) => withIsoTimes(doc.data()))
}

// Builds the nested structure from the three linked collections.
export function nestSessions(sessions, tasks, attempts) {
  return sessions.map((session) => ({
    ...session,
    tasks: tasks
      .filter((task) => task.sessionId === session.sessionId)
      .sort((a, b) => new Date(a.startTime) - new Date(b.startTime))
      .map((task) => ({
        ...task,
        attempts: attempts
          .filter((attempt) => attempt.taskId === task.taskId)
          .sort((a, b) => a.attemptNumber - b.attemptNumber),
      })),
  }))
}

export async function fetchSessions() {
  // Set VITE_USE_MOCK=true in .env.local to work with the mock data instead.
  if (import.meta.env.VITE_USE_MOCK === 'true') return mockSessions

  const [sessions, tasks, attempts] = await Promise.all([
    readCollection('sessions'),
    readCollection('tasks'),
    readCollection('attempts'),
  ])
  return nestSessions(sessions, tasks, attempts)
}