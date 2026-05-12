import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import api from '../lib/api.js'
import { useAuth } from '../hooks/useAuth.js'

export default function Watchlist() {
  const { token } = useAuth()
  const [items, setItems] = useState([])
  const [notice, setNotice] = useState('')

  useEffect(() => {
    let active = true

    api
      .getWatchlist(token)
      .then((data) => {
        if (active) {
          setItems(Array.isArray(data) ? data : [])
        }
      })
      .catch((error) => {
        if (active) setNotice(error.message)
      })

    return () => {
      active = false
    }
  }, [token])

  const handleRemove = async (artworkId) => {
    try {
      await api.removeFromWatchlist(artworkId, token)
      setItems((prev) => prev.filter((item) => item.artworkId !== artworkId))
    } catch (error) {
      setNotice(error.message)
    }
  }

  return (
    <div className="stack">
      <div className="section-title">Your watchlist</div>
      {notice && <div className="notice error">{notice}</div>}
      {items.length === 0 ? (
        <div className="notice warning">Your watchlist is empty.</div>
      ) : (
        <div className="list">
          {items.map((item) => (
            <div className="list-item" key={item.id} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <div style={{ flex: 1 }}>
                <Link 
                  to={`/artworks/${item.artworkId}`} 
                  className="card-title" 
                  style={{ textDecoration: 'none', color: 'var(--ink)', cursor: 'pointer', display: 'block', marginBottom: '4px' }}
                >
                  {item.artworkTitle}
                </Link>
                <div className="meta">
                  New bid alerts: {item.notifyOnNewBid ? 'On' : 'Off'} | Ending alerts:{' '}
                  {item.notifyOnAuctionEnding ? 'On' : 'Off'}
                </div>
              </div>
              <div style={{ display: 'flex', gap: '8px' }}>
                <Link to={`/artworks/${item.artworkId}`} className="button ghost" style={{ fontSize: '12px' }}>
                  View
                </Link>
                <button className="button danger" type="button" onClick={() => handleRemove(item.artworkId)} style={{ fontSize: '12px' }}>
                  Remove
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
