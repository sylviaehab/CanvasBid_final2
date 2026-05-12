import { useEffect, useMemo, useState } from 'react'
import api from '../lib/api.js'
import { useAuth } from '../hooks/useAuth.js'
import { formatDateTime, formatMoney, toIsoFromLocal } from '../lib/format.js'
import StatusBadge from '../components/StatusBadge.jsx'

const emptyForm = {
  title: '',
  description: '',
  category: '',
  tags: '',
  imageUrl: '',
  initialPrice: '',
  buyNowPrice: '',
  auctionStartTime: '',
  auctionEndTime: '',
}

export default function ArtistDashboard() {
  const { user, token } = useAuth()
  const [artworks, setArtworks] = useState([])
  const [form, setForm] = useState(emptyForm)
  const [notice, setNotice] = useState('')
  const [editingId, setEditingId] = useState(null)
  const [editForm, setEditForm] = useState(emptyForm)
  const [extendInputs, setExtendInputs] = useState({})

  const myArtworks = useMemo(
    () => artworks.filter((item) => item.artistId === user?.id),
    [artworks, user]
  )

  useEffect(() => {
    let active = true

    api
      .getArtworks()
      .then((data) => {
        if (active) setArtworks(Array.isArray(data) ? data : [])
      })
      .catch((error) => {
        if (active) setNotice(error.message)
      })

    return () => {
      active = false
    }
  }, [])

  const handleCreate = async (event) => {
    event.preventDefault()
    setNotice('')

    const payload = {
      title: form.title,
      description: form.description,
      category: form.category,
      tags: form.tags,
      imageUrl: form.imageUrl,
      initialPrice: Number(form.initialPrice),
      buyNowPrice: Number(form.buyNowPrice || 0),
      auctionStartTime: toIsoFromLocal(form.auctionStartTime),
      auctionEndTime: toIsoFromLocal(form.auctionEndTime),
    }

    if (!payload.auctionStartTime || !payload.auctionEndTime) {
      setNotice('Please provide valid auction times.')
      return
    }

    try {
      const created = await api.createArtwork(payload, token)
      setArtworks((prev) => [created, ...prev])
      setForm(emptyForm)
    } catch (error) {
      setNotice(error.message)
    }
  }

  const startEdit = (artwork) => {
    setEditingId(artwork.id)
    setEditForm({
      title: artwork.title,
      description: artwork.description,
      category: artwork.category,
      tags: artwork.tags,
      imageUrl: artwork.imageUrl,
      initialPrice: artwork.initialPrice,
      buyNowPrice: artwork.buyNowPrice,
      auctionStartTime: new Date(artwork.auctionStartTime).toISOString().slice(0, 16),
      auctionEndTime: new Date(artwork.auctionEndTime).toISOString().slice(0, 16),
    })
  }

  const handleUpdate = async (artwork) => {
    setNotice('')
    const payload = {}

    if (editForm.title !== artwork.title) payload.title = editForm.title
    if (editForm.description !== artwork.description) payload.description = editForm.description
    if (editForm.category !== artwork.category) payload.category = editForm.category
    if (editForm.tags !== artwork.tags) payload.tags = editForm.tags
    if (editForm.imageUrl !== artwork.imageUrl) payload.imageUrl = editForm.imageUrl
    if (Number(editForm.initialPrice) !== Number(artwork.initialPrice)) {
      payload.initialPrice = Number(editForm.initialPrice)
    }
    if (Number(editForm.buyNowPrice) !== Number(artwork.buyNowPrice)) {
      payload.buyNowPrice = Number(editForm.buyNowPrice)
    }

    const startIso = toIsoFromLocal(editForm.auctionStartTime)
    const endIso = toIsoFromLocal(editForm.auctionEndTime)

    if (startIso && startIso !== artwork.auctionStartTime) payload.auctionStartTime = startIso
    if (endIso && endIso !== artwork.auctionEndTime) payload.auctionEndTime = endIso

    if (Object.keys(payload).length === 0) {
      setNotice('No changes to update.')
      return
    }

    try {
      await api.updateArtwork(artwork.id, payload, token)
      setArtworks((prev) =>
        prev.map((item) => (item.id === artwork.id ? { ...item, ...payload } : item))
      )
      setEditingId(null)
    } catch (error) {
      setNotice(error.message)
    }
  }

  const handleDelete = async (artworkId) => {
    if (!window.confirm('Delete this artwork?')) return

    try {
      await api.deleteArtwork(artworkId, token)
      setArtworks((prev) => prev.filter((item) => item.id !== artworkId))
    } catch (error) {
      setNotice(error.message)
    }
  }

  const handleExtend = async (artworkId) => {
    const value = extendInputs[artworkId]
    const iso = toIsoFromLocal(value)
    if (!iso) {
      setNotice('Choose a valid new end time.')
      return
    }

    try {
      await api.extendAuction(artworkId, iso, token)

      // Update local state to reflect the new end time immediately
      setArtworks((prev) =>
        prev.map((item) => item.id === artworkId ? { ...item, auctionEndTime: iso } : item)
      )

      setNotice('Auction end time updated.')
      setExtendInputs(prev => {
        const next = { ...prev }
        delete next[artworkId]
        return next
      })
    } catch (error) {
      setNotice(error.message)
    }
  }

  return (
    <div className="stack">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '16px' }}>
        <div>
          <div className="section-title" style={{ margin: '0 0 4px' }}>Artist studio</div>
          <p className="helper" style={{ margin: 0 }}>Create and manage your artwork auctions</p>
        </div>
        <div className="tag" style={{ whiteSpace: 'nowrap' }}>{myArtworks.length} artworks</div>
      </div>
      {notice && <div className="notice">{notice}</div>}

      <div className="split" style={{ marginBottom: '32px' }}>
        <div className="panel">
          <div className="section-title" style={{ margin: '0 0 20px', fontSize: '24px' }}>➕ Create new artwork</div>
          <form className="form" onSubmit={handleCreate} style={{ gap: '16px' }}>
            <div>
              <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Title *</div>
              <input
                className="input"
                placeholder="e.g., Sunset in the Valley"
                value={form.title}
                onChange={(event) => setForm((prev) => ({ ...prev, title: event.target.value }))}
                required
              />
            </div>
            <div>
              <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Description *</div>
              <textarea
                className="textarea"
                placeholder="Tell buyers about your artwork..."
                value={form.description}
                onChange={(event) => setForm((prev) => ({ ...prev, description: event.target.value }))}
                required
              />
            </div>
            <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Category *</div>
                <input
                  className="input"
                  placeholder="Painting, Sculpture, etc."
                  value={form.category}
                  onChange={(event) => setForm((prev) => ({ ...prev, category: event.target.value }))}
                  required
                />
              </div>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Tags</div>
                <input
                  className="input"
                  placeholder="Modern, Abstract, etc."
                  value={form.tags}
                  onChange={(event) => setForm((prev) => ({ ...prev, tags: event.target.value }))}
                />
              </div>
            </div>
            <div>
              <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Image URL *</div>
              <input
                className="input"
                placeholder="https://example.com/image.jpg"
                value={form.imageUrl}
                onChange={(event) => setForm((prev) => ({ ...prev, imageUrl: event.target.value }))}
                required
              />
            </div>
            <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Starting Price *</div>
                <input
                  className="input"
                  placeholder="100"
                  type="number"
                  min="0"
                  step="0.01"
                  value={form.initialPrice}
                  onChange={(event) => setForm((prev) => ({ ...prev, initialPrice: event.target.value }))}
                  required
                />
              </div>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Buy Now Price</div>
                <input
                  className="input"
                  placeholder="500"
                  type="number"
                  min="0"
                  step="0.01"
                  value={form.buyNowPrice}
                  onChange={(event) => setForm((prev) => ({ ...prev, buyNowPrice: event.target.value }))}
                />
              </div>
            </div>
            <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Auction Starts *</div>
                <input
                  className="input"
                  type="datetime-local"
                  value={form.auctionStartTime}
                  onChange={(event) => setForm((prev) => ({ ...prev, auctionStartTime: event.target.value }))}
                  required
                />
              </div>
              <div>
                <div className="helper" style={{ marginBottom: '6px', fontWeight: '600' }}>Auction Ends *</div>
                <input
                  className="input"
                  type="datetime-local"
                  value={form.auctionEndTime}
                  onChange={(event) => setForm((prev) => ({ ...prev, auctionEndTime: event.target.value }))}
                  required
                />
              </div>
            </div>
            <button className="button primary" type="submit" style={{ width: '100%', padding: '14px' }}>
              🎨 Create artwork
            </button>
          </form>
        </div>

        <div className="panel">
          <div className="section-title" style={{ margin: '0 0 20px', fontSize: '24px' }}>📊 Quick stats</div>
          <div className="stack" style={{ gap: '12px' }}>
            <div style={{
              background: 'linear-gradient(135deg, rgba(44, 122, 123, 0.1) 0%, rgba(44, 122, 123, 0.05) 100%)',
              padding: '16px',
              borderRadius: 'var(--radius-sm)',
              border: '1px solid rgba(44, 122, 123, 0.2)'
            }}>
              <div className="helper">Total artworks</div>
              <div style={{ fontSize: '32px', fontWeight: '700', color: 'var(--teal)' }}>
                {myArtworks.length}
              </div>
            </div>
            <div style={{
              background: 'linear-gradient(135deg, rgba(244, 183, 64, 0.1) 0%, rgba(244, 183, 64, 0.05) 100%)',
              padding: '16px',
              borderRadius: 'var(--radius-sm)',
              border: '1px solid rgba(244, 183, 64, 0.2)'
            }}>
              <div className="helper">Active</div>
              <div style={{ fontSize: '24px', fontWeight: '700', color: 'var(--gold-dark)' }}>
                {myArtworks.filter(a => a.status === 'Active').length}
              </div>
            </div>
            {/* <div style={{
              background: 'linear-gradient(135deg, rgba(139, 95, 184, 0.1) 0%, rgba(139, 95, 184, 0.05) 100%)',
              padding: '16px',
              borderRadius: 'var(--radius-sm)',
              border: '1px solid rgba(139, 95, 184, 0.2)'
            }}>
              <div className="helper">Completed</div>
              <div style={{ fontSize: '24px', fontWeight: '700', color: 'var(--purple)' }}>
                {myArtworks.filter(a => a.status === 'Closed' || a.status === 'Sold').length}
              </div>
            </div> */}
          </div>
        </div>
      </div>

      <div className="panel">
        <div className="section-title" style={{ margin: '0 0 20px' }}>🎯 Your listings</div>
        {myArtworks.length === 0 ? (
          <div className="flex-center" style={{ minHeight: '300px', flexDirection: 'column', gap: '16px', color: 'var(--ink-lighter)' }}>
            <div style={{ fontSize: '48px' }}>🖼️</div>
            <div>No artworks yet. Create your first listing to get started!</div>
          </div>
        ) : (
          <div className="list">
            {myArtworks.map((artwork) => (
              <div key={artwork.id} className="list-item" style={{ alignItems: 'flex-start', gap: '20px' }}>
                <img
                  src={artwork.imageUrl || 'https://placehold.co/80x80/faf9f6/d4af37?text=Art'}
                  alt={artwork.title}
                  onError={(e) => { e.target.onerror = null; e.target.src = 'https://placehold.co/80x80/faf9f6/d4af37?text=Art'; }}
                  style={{ width: '80px', height: '80px', borderRadius: 'var(--radius-sm)', objectFit: 'cover', background: 'var(--sand)' }}
                />
                <div style={{ flex: 1 }}>
                  <div className="card-title" style={{ marginBottom: '4px' }}>{artwork.title}</div>
                  <div className="helper" style={{ marginBottom: '8px' }}>
                    {formatMoney(artwork.initialPrice)} • Ends {formatDateTime(artwork.auctionEndTime)}
                  </div>
                  <div style={{ marginBottom: '12px' }}>
                    <StatusBadge status={artwork.status} />
                  </div>
                  {editingId === artwork.id ? (
                    <div className="form" style={{ marginTop: '12px', gap: '12px', paddingTop: '12px', borderTop: '1px solid rgba(31, 29, 26, 0.1)' }}>
                      <div className="helper" style={{ fontWeight: '600', marginBottom: '8px' }}>Edit artwork</div>
                      <input
                        className="input"
                        value={editForm.title}
                        placeholder="Title"
                        onChange={(event) => setEditForm((prev) => ({ ...prev, title: event.target.value }))}
                      />
                      <textarea
                        className="textarea"
                        value={editForm.description}
                        placeholder="Description"
                        onChange={(event) =>
                          setEditForm((prev) => ({ ...prev, description: event.target.value }))
                        }
                      />
                      <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
                        <input
                          className="input"
                          placeholder="Category"
                          value={editForm.category}
                          onChange={(event) =>
                            setEditForm((prev) => ({ ...prev, category: event.target.value }))
                          }
                        />
                        <input
                          className="input"
                          placeholder="Tags"
                          value={editForm.tags}
                          onChange={(event) => setEditForm((prev) => ({ ...prev, tags: event.target.value }))}
                        />
                      </div>
                      <input
                        className="input"
                        placeholder="Image URL"
                        value={editForm.imageUrl}
                        onChange={(event) =>
                          setEditForm((prev) => ({ ...prev, imageUrl: event.target.value }))
                        }
                      />
                      <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
                        <div>
                          <div className="helper" style={{ marginBottom: '4px' }}>Starting price</div>
                          <input
                            className="input"
                            type="number"
                            value={editForm.initialPrice}
                            onChange={(event) =>
                              setEditForm((prev) => ({ ...prev, initialPrice: event.target.value }))
                            }
                          />
                        </div>
                        <div>
                          <div className="helper" style={{ marginBottom: '4px' }}>Buy now price</div>
                          <input
                            className="input"
                            type="number"
                            value={editForm.buyNowPrice}
                            onChange={(event) =>
                              setEditForm((prev) => ({ ...prev, buyNowPrice: event.target.value }))
                            }
                          />
                        </div>
                      </div>
                      <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '12px' }}>
                        <input
                          className="input"
                          type="datetime-local"
                          value={editForm.auctionStartTime}
                          onChange={(event) =>
                            setEditForm((prev) => ({ ...prev, auctionStartTime: event.target.value }))
                          }
                        />
                        <input
                          className="input"
                          type="datetime-local"
                          value={editForm.auctionEndTime}
                          onChange={(event) =>
                            setEditForm((prev) => ({ ...prev, auctionEndTime: event.target.value }))
                          }
                        />
                      </div>
                      <div className="grid" style={{ gridTemplateColumns: '1fr 1fr', gap: '8px' }}>
                        <button
                          className="button primary"
                          type="button"
                          onClick={() => handleUpdate(artwork)}
                        >
                          ✓ Save
                        </button>
                        <button
                          className="button ghost"
                          type="button"
                          onClick={() => setEditingId(null)}
                        >
                          Cancel
                        </button>
                      </div>
                    </div>
                  ) : (
                    <div className="grid" style={{ gridTemplateColumns: 'repeat(3, 1fr)', gap: '8px' }}>
                      <button className="button ghost" type="button" onClick={() => startEdit(artwork)} style={{ fontSize: '12px', color: 'var(--gold-dark)', borderColor: 'var(--gold-light)' }}>
                        ✏️ Edit
                      </button>
                      <button className="button danger" type="button" onClick={() => handleDelete(artwork.id)} style={{ fontSize: '12px' }}>
                        🗑️ Delete
                      </button>
                      <div style={{ display: 'flex', gap: '4px' }}>
                        <input
                          className="input"
                          type="datetime-local"
                          value={extendInputs[artwork.id] || ''}
                          onChange={(event) =>
                            setExtendInputs((prev) => ({ ...prev, [artwork.id]: event.target.value }))
                          }
                          style={{ padding: '8px 10px', fontSize: '11px' }}
                        />
                        <button
                          className="button primary"
                          type="button"
                          onClick={() => handleExtend(artwork.id)}
                          style={{ fontSize: '12px', padding: '8px 12px' }}
                        >
                          Extend
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
