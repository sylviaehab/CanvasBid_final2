export default function StatusBadge({ status }) {
  // If status is 0 (Pending integer), or the string "Pending", handle it correctly.
  // Note: Backend is now sending strings like "Active", "Pending", "Sold".
  const displayStatus = (status !== undefined && status !== null) ? status.toString() : 'Pending'
  const normalized = displayStatus.toLowerCase()
  const className = `badge ${normalized}`
  
  return <span className={className}>{displayStatus}</span>
}
