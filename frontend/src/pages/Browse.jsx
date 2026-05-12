import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import api, { SIGNALR_BASE_URL } from '../lib/api.js'
import ArtworkCard from '../components/ArtworkCard.jsx'

export default function Browse() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [artworks, setArtworks] = useState([])
  const [notice, setNotice] = useState('')
  const [filters, setFilters] = useState({
    artistName: searchParams.get('artistName') || '',
    category: searchParams.get('category') || '',
    tags: searchParams.get('tags') || '',
  })

  const hasFilters = useMemo(
    () => Object.values(filters).some((value) => value && value.trim() !== ''),
    [filters]
  )

  const load = async (active = true) => {
    try {
      const data = hasFilters ? await api.searchArtworks(filters) : await api.getArtworks()
      if (active) {
        setArtworks(Array.isArray(data) ? data : [])
        setNotice('')
      }
    } catch (error) {
      if (active) {
        setNotice(error.message)
        setArtworks([])
      }
    }
  }

  useEffect(() => {
    let active = true
    load(active)
    return () => { active = false }
  }, [filters, hasFilters])

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl(`${SIGNALR_BASE_URL}/auctionHub`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('NewArtworkAvailable', () => {
      // Refresh the list when a new artwork is approved
      load()
    })

    connection.on('AuctionClosed', () => {
      // Refresh the list when an auction ends to update statuses
      load()
    })

    connection.start().catch(err => console.error('SignalR Connection Error: ', err))

    return () => {
      connection.stop().catch(() => {})
    }
  }, [filters, hasFilters])

  const handleSubmit = (event) => {
    event.preventDefault()
    const params = new URLSearchParams()
    Object.entries(filters).forEach(([key, value]) => {
      if (value) params.set(key, value)
    })
    setSearchParams(params)
  }

  return (
    <div className="stack">
      <div className="section-title">Explore auctions</div>
      <form className="form" onSubmit={handleSubmit}>
        <div className="form-row">
          <input
            className="input"
            placeholder="Artist name"
            value={filters.artistName}
            onChange={(event) =>
              setFilters((prev) => ({ ...prev, artistName: event.target.value }))
            }
          />
          <input
            className="input"
            placeholder="Category"
            value={filters.category}
            onChange={(event) => setFilters((prev) => ({ ...prev, category: event.target.value }))}
          />
          <input
            className="input"
            placeholder="Tags"
            value={filters.tags}
            onChange={(event) => setFilters((prev) => ({ ...prev, tags: event.target.value }))}
          />
        </div>
        <button className="button primary" type="submit">
          Apply filters
        </button>
      </form>

      {notice && <div className="notice error">{notice}</div>}

      {artworks.length === 0 ? (
        <div className="notice warning">No artworks found for these filters.</div>
      ) : (
        <div className="grid">
          {artworks.map((artwork) => (
            <ArtworkCard key={artwork.id} artwork={artwork} />
          ))}
        </div>
      )}
    </div>
  )
}
