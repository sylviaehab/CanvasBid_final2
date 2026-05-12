import { Link } from 'react-router-dom'
import { formatDateTime, formatMoney } from '../lib/format.js'
import StatusBadge from './StatusBadge.jsx'

export default function ArtworkCard({ artwork }) {
  if (!artwork) return null

  // Show Current Bid if it exists and is higher than Initial Price
  const hasBids = artwork.currentBid > artwork.initialPrice
  const displayPrice = hasBids ? artwork.currentBid : artwork.initialPrice
  const priceLabel = hasBids ? 'Current' : 'Starting'

  return (
    <Link to={`/artworks/${artwork.id}`} className="card">
      <img src={artwork.imageUrl} alt={artwork.title} style={{ borderRadius: '16px' }} />
      <div className="card-title">{artwork.title}</div>
      <div className="helper">{artwork.artistName}</div>
      <div className="stack" style={{ marginTop: '10px' }}>
        <div className="tag">{priceLabel} {formatMoney(displayPrice)}</div>
        <StatusBadge status={artwork.status} />
        <div className="helper">Ends {formatDateTime(artwork.auctionEndTime)}</div>
      </div>
    </Link>
  )
}
