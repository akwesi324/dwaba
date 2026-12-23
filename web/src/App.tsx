import { startGuide } from './masked-guide';
import Stage from './Stage';
import React, { useCallback, useEffect, useState } from 'react';
import { api, getApiBaseUrl, setApiBaseUrl, setAuthToken } from './api';
import {
  AdminOrderRowDto,
  AdminUserRowDto,
  CropDto,
  ListingCardDto,
  ListingDetailDto,
  MeDto,
  MetricsDto,
  OrderDto,
  RegionDto,
  VerificationItemDto,
} from './types';

type Tab = 'market' | 'orders' | 'harvests' | 'admin' | 'account';

const DEMO_ACCOUNTS = [
  { label: 'Demo Buyer', sub: 'Kejetia Wholesale', phone: '+233200000400', role: 'buyer' },
  { label: 'Demo Farmer', sub: 'Serwaa Farms', phone: '+233200000301', role: 'farmer' },
  { label: 'Demo Driver', sub: 'Ashanti Logistics', phone: '+233200000500', role: 'driver' },
  { label: 'Dwaba Admin', sub: 'Platform Ops', phone: '+233200000000', role: 'admin' },
];

export default function App() {
  const [tab, setTab] = useState<Tab>('market');
  const [darkMode, setDarkMode] = useState(true);
  const [paneOpen, setPaneOpen] = useState(true);
  const [cropsOpen, setCropsOpen] = useState(true);
  const [regionsOpen, setRegionsOpen] = useState(true);
  const [me, setMe] = useState<MeDto | null>(null);
  const [banner, setBanner] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Market state
  const [crops, setCrops] = useState<CropDto[]>([]);
  const [regions, setRegions] = useState<RegionDto[]>([]);
  const [listings, setListings] = useState<ListingCardDto[]>([]);
  const [cropFilter, setCropFilter] = useState('');
  const [regionFilter, setRegionFilter] = useState('');
  const [sort, setSort] = useState<'distance' | 'price' | 'freshness'>('distance');
  const [detail, setDetail] = useState<ListingDetailDto | null>(null);
  const [orderQty, setOrderQty] = useState('5');
  const [dropoffAddress, setDropoffAddress] = useState('Kejetia Market, Kumasi');
  const [buyerNote, setBuyerNote] = useState('');

  // Orders & Farmer state
  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [myListings, setMyListings] = useState<ListingCardDto[]>([]);
  const [newCropId, setNewCropId] = useState('');
  const [newRegionId, setNewRegionId] = useState('');
  const [newQty, setNewQty] = useState('25');
  const [newPriceGhs, setNewPriceGhs] = useState('120');
  const [newDesc, setNewDesc] = useState('');

  // Admin state
  const [metrics, setMetrics] = useState<MetricsDto | null>(null);
  const [verifications, setVerifications] = useState<VerificationItemDto[]>([]);
  const [adminUsers, setAdminUsers] = useState<AdminUserRowDto[]>([]);
  const [adminOrders, setAdminOrders] = useState<AdminOrderRowDto[]>([]);

  // Auth state
  const [apiUrl, setApiUrl] = useState(getApiBaseUrl());
  const [phone, setPhone] = useState('+233200000400');
  const [role, setRole] = useState('buyer');
  const [otpCode, setOtpCode] = useState('');
  const [otpSent, setOtpSent] = useState(false);

  const notify = (msg: string) => {
    setError(null);
    setBanner(msg);
  };

  const loadMarket = useCallback(async () => {
    try {
      setError(null);
      const [c, r, l] = await Promise.all([
        api.getCrops(),
        api.getRegions(),
        api.searchListings({
          crop: cropFilter || undefined,
          regionId: regionFilter || undefined,
          sort,
        }),
      ]);
      setCrops(c);
      setRegions(r);
      setListings(l.items);
      if (c.length && !newCropId) setNewCropId(c[0].id);
      if (r.length && !newRegionId) setNewRegionId(r[0].id);
    } catch (e: any) {
      setError(e?.message || 'Failed to load marketplace.');
    }
  }, [cropFilter, regionFilter, sort, newCropId, newRegionId]);

  const loadOrders = useCallback(async () => {
    if (!me) return;
    try {
      setOrders(await api.getMyOrders());
    } catch (e: any) {
      setError(e?.message || 'Failed to load orders.');
    }
  }, [me]);

  const loadFarmerListings = useCallback(async () => {
    if (!me || me.role !== 'Farmer') return;
    try {
      setMyListings(await api.getMyListings());
    } catch (e: any) {
      setError(e?.message || 'Failed to load farmer listings.');
    }
  }, [me]);

  const loadAdmin = useCallback(async () => {
    if (!me || me.role !== 'Admin') return;
    try {
      const [m, v, u, o] = await Promise.all([
        api.adminMetrics(),
        api.adminVerifications(),
        api.adminUsers(),
        api.adminOrders(),
      ]);
      setMetrics(m);
      setVerifications(v);
      setAdminUsers(u);
      setAdminOrders(o);
    } catch (e: any) {
      setError(e?.message || 'Failed to load admin console.');
    }
  }, [me]);

  useEffect(() => {
    document.body.classList.toggle('dark', darkMode);
  }, [darkMode]);

  useEffect(() => {
    loadMarket();
  }, [loadMarket]);

  // Live stock refresh every 10 seconds while browsing Market
  useEffect(() => {
    if (tab !== 'market') return;
    const id = setInterval(() => {
      loadMarket();
    }, 10000);
    return () => clearInterval(id);
  }, [tab, loadMarket]);

  useEffect(() => {
    if (tab === 'orders') loadOrders();
    if (tab === 'harvests') loadFarmerListings();
    if (tab === 'admin') loadAdmin();
  }, [tab, loadOrders, loadFarmerListings, loadAdmin]);

  const demoLogin = async (demoPhone: string, demoRole: string) => {
    try {
      setError(null);
      const otp = await api.requestOtp(demoPhone, demoRole);
      if (!otp.devCode) {
        setPhone(demoPhone);
        setRole(demoRole);
        setOtpSent(true);
        return;
      }
      const auth = await api.verifyOtp(demoPhone, otp.devCode);
      setAuthToken(auth.token);
      const profile = await api.getMe();
      setMe(profile);
      notify(`Signed in as ${profile.fullName || profile.phone} (${profile.role})`);
      if (profile.role === 'Admin') setTab('admin');
      else if (profile.role === 'Farmer') setTab('harvests');
      else setTab('market');
    } catch (e: any) {
      setError(e?.message || 'Sign-in failed');
    }
  };

  // Masked Group starting guide: once per account on this device, after signing in. The Guide button reopens it.
  const guide = (force = false) => {
    if (!me) return;
    startGuide({ id: `dwaba:${me.userId}`, accent: '#1b4332', force, steps: [
      { title: `Welcome${me.fullName ? `, ${me.fullName}` : ''}`, body: `Dwaba is a fresh produce marketplace for farmers, buyers and drivers. You are signed in as a ${me.role.toLowerCase()}.` },
      { title: 'Market', body: 'Browse harvests and sort them by distance, price or freshness.', target: '[data-guide="market"]' },
      { title: 'Orders and payment', body: 'Follow each order through delivery. Payment is held until the order is complete.', target: '[data-guide="orders"]' },
      ...(me.role === 'Farmer' ? [{ title: 'Your harvests', body: 'List what you have harvested so buyers can find it.', target: '[data-guide="harvests"]' }] : []),
      ...(me.role === 'Admin' ? [{ title: 'Admin console', body: 'Verify farmers and review users and orders across the marketplace.', target: '[data-guide="admin"]' }] : []),
      { title: 'Your account', body: 'Your profile and sign out. The Guide button opens this again.', target: '[data-guide="account"]' },
    ] });
  };
  useEffect(() => { const t = setTimeout(() => guide(), 700); return () => clearTimeout(t); }, [me?.userId]);

  const placeOrder = async () => {
    if (!detail) return;
    if (!me) {
      setDetail(null);
      setTab('account');
      return;
    }
    try {
      await api.createOrder({
        listingId: detail.id,
        quantity: parseInt(orderQty, 10) || 1,
        dropoffAddress: dropoffAddress.trim() || undefined,
        buyerNote: buyerNote.trim() || undefined,
      });
      setDetail(null);
      await loadMarket();
      notify('Purchase placed! Stock updated and funds enter escrow once the farmer accepts.');
    } catch (e: any) {
      setError(e?.message || 'Order failed');
    }
  };

  const createListing = async (e: React.FormEvent) => {
    e.preventDefault();
    const reg = regions.find((r) => r.id === newRegionId);
    if (!reg || !newCropId) return;
    try {
      await api.createListing({
        cropId: newCropId,
        regionId: reg.id,
        quantityAvailable: parseInt(newQty, 10) || 1,
        pricePerUnitMinor: Math.round((parseFloat(newPriceGhs) || 1) * 100),
        latitude: reg.latitude,
        longitude: reg.longitude,
        description: newDesc.trim() || undefined,
      });
      setNewDesc('');
      notify('Harvest listing published!');
      loadFarmerListings();
      loadMarket();
    } catch (e: any) {
      setError(e?.message || 'Could not publish listing');
    }
  };

  return (
    <div>
      <header className="topbar">
        <div className="brand">
          <h1>DWABA</h1>
        </div>
      </header>

      <nav className="navbar">
        <button data-guide="market" className={`nav-btn ${tab === 'market' ? 'active' : ''}`} onClick={() => setTab('market')}>
          Market
        </button>
        <button data-guide="orders" className={`nav-btn ${tab === 'orders' ? 'active' : ''}`} onClick={() => setTab('orders')}>
          Orders & Escrow
        </button>
        <button data-guide="harvests" className={`nav-btn ${tab === 'harvests' ? 'active' : ''}`} onClick={() => setTab('harvests')}>
          Farmer Harvests
        </button>
        <button data-guide="admin" className={`nav-btn ${tab === 'admin' ? 'active' : ''}`} onClick={() => setTab('admin')}>
          Admin Console
        </button>
        <button data-guide="account" className={`nav-btn ${tab === 'account' ? 'active' : ''}`} onClick={() => setTab('account')}>
          {me ? `${me.role}: ${me.fullName || me.phone}` : 'Sign In'}
        </button>
        {me && <button className="theme-toggle" data-guide-replay onClick={() => guide(true)}>Guide</button>}
        <button className="theme-toggle" onClick={() => setDarkMode((d) => !d)}>
          {darkMode ? '☀ Light' : '☾ Dark'}
        </button>
      </nav>

      {tab === 'market' && (
        <section className="stall">
          <div className="awning" aria-hidden="true" />
          <p className="stall-word" aria-hidden="true">fresh</p>
          <Stage className="stall-fruit" />
          <div className="stall-copy">
            <h2>From the farm to your kitchen, by name</h2>
            <p>Buy from farmers in all 16 regions. Your payment is held until the order arrives.</p>
          </div>
          <ul className="tags">{listings.slice(0, 3).map((l) => <li key={l.id}><b>{l.crop}</b><span>{l.price} a {l.unit.toLowerCase()}</span></li>)}</ul>
        </section>
      )}

      <main className="main">
        {!import.meta.env.DEV && <p className="muted">View-only demo with sample data. Sign in with a demo account to see each role.</p>}
        {banner && <div className="ok-banner">{banner}</div>}
        {error && <div className="alert">{error}</div>}

        {tab === 'market' && (
          <div className="market-layout">
            <aside className={`filter-pane ${paneOpen ? '' : 'collapsed'}`}>
              <button className="pane-toggle-btn" onClick={() => setPaneOpen((o) => !o)}>
                {paneOpen ? '◀ Hide Filters' : '☰ Filters'}
              </button>

              {paneOpen && (
                <>
                  <div className="pane-section">
                    <button className="pane-section-header" onClick={() => setCropsOpen((o) => !o)}>
                      <span>Available Crops ({crops.length})</span>
                      <span>{cropsOpen ? '▾' : '▸'}</span>
                    </button>
                    {cropsOpen && (
                      <div className="pane-list">
                        <button
                          className={`pane-item ${!cropFilter ? 'active' : ''}`}
                          onClick={() => setCropFilter('')}
                        >
                          All Crops
                        </button>
                        {crops.map((c) => (
                          <button
                            key={c.id}
                            className={`pane-item ${cropFilter === c.slug ? 'active' : ''}`}
                            onClick={() => setCropFilter(cropFilter === c.slug ? '' : c.slug)}
                          >
                            {c.name}
                          </button>
                        ))}
                      </div>
                    )}
                  </div>

                  <div className="pane-section">
                    <button className="pane-section-header" onClick={() => setRegionsOpen((o) => !o)}>
                      <span>All Regions ({regions.length})</span>
                      <span>{regionsOpen ? '▾' : '▸'}</span>
                    </button>
                    {regionsOpen && (
                      <div className="pane-list">
                        <button
                          className={`pane-item ${!regionFilter ? 'active' : ''}`}
                          onClick={() => setRegionFilter('')}
                        >
                          All 16 Regions
                        </button>
                        {regions.map((r) => (
                          <button
                            key={r.id}
                            className={`pane-item ${regionFilter === r.id ? 'active' : ''}`}
                            onClick={() => setRegionFilter(regionFilter === r.id ? '' : r.id)}
                          >
                            {r.name}
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                </>
              )}
            </aside>

            <div className="market-content">
              <div className="toolbar">
                <span className="muted">
                  Showing {listings.length} active listing{listings.length === 1 ? '' : 's'}
                </span>
                <select
                  style={{ width: 180, marginTop: 0 }}
                  value={sort}
                  onChange={(e) => setSort(e.target.value as any)}
                >
                  <option value="distance">Sort: Distance</option>
                  <option value="price">Sort: Price</option>
                  <option value="freshness">Sort: Freshness</option>
                </select>
              </div>

              <div className="grid">
                {listings.map((l) => {
                  const isOut = l.quantityAvailable <= 0 || l.status === 'SoldOut';
                  return (
                    <div className={`card ${isOut ? 'out-of-stock' : ''}`} key={l.id}>
                      {isOut && <div className="oos-ribbon">OUT OF STOCK</div>}
                      <div className="row-between">
                        <h3>{l.crop}</h3>
                        <span className="price">{l.price} / {l.unit}</span>
                      </div>
                      <div className="muted">
                        {l.farmerName} • {l.region}
                      </div>
                      <div className="row-between">
                        <span className={`badge ${l.perishable ? 'warn' : ''}`}>
                          {l.freshnessDaysLeft > 0 ? `${l.freshnessDaysLeft}d freshness left` : 'Harvested today'}
                        </span>
                        <span className="muted">
                          {isOut ? '0 left' : `${l.quantityAvailable} ${l.unit}(s) left`}
                        </span>
                      </div>
                      {isOut && (
                        <div className="restock-pill">
                          {l.estimatedRestockText || 'ML Estimate: Back in stock soon'}
                        </div>
                      )}
                      <button
                        className="btn"
                        disabled={isOut}
                        onClick={async () => {
                          setDetail(await api.getListingDetail(l.id));
                          setOrderQty('5');
                        }}
                      >
                        {isOut ? 'Out of Stock' : 'Inspect & Order'}
                      </button>
                    </div>
                  );
                })}
              </div>
            </div>
          </div>
        )}

        {tab === 'orders' && (
          <div className="grid">
            {!me ? (
              <div className="card">
                <h3>Sign in required</h3>
                <p className="muted">Sign in on the Account tab to view or manage escrow orders.</p>
                <button className="btn" onClick={() => setTab('account')}>Go to Sign In</button>
              </div>
            ) : orders.length === 0 ? (
              <div className="card"><p className="muted">No orders yet for {me.role}.</p></div>
            ) : (
              orders.map((o) => (
                <div className="card" key={o.id}>
                  <div className="row-between">
                    <h3>{o.quantity} {o.unit}(s) {o.crop}</h3>
                    <span className="price">{o.total}</span>
                  </div>
                  <div className="row-between">
                    <span className="badge">Order: {o.status}</span>
                    <span className="badge warn">Escrow: {o.paymentStatus}</span>
                  </div>
                  <div className="muted">Buyer: {o.buyerName} • Farmer: {o.farmerName}</div>
                  {o.delivery?.driverName && (
                    <div className="muted">Driver: {o.delivery.driverName} ({o.delivery.status})</div>
                  )}
                  <div className="demo-row">
                    {me.role === 'Farmer' && o.status === 'Placed' && (
                      <>
                        <button className="btn" onClick={() => api.acceptOrder(o.id).then(() => { notify('Accepted & held in escrow'); loadOrders(); })}>
                          Accept (Hold Escrow)
                        </button>
                        <button className="btn danger" onClick={() => api.rejectOrder(o.id, 'Out of stock').then(() => { notify('Rejected'); loadOrders(); })}>
                          Reject
                        </button>
                      </>
                    )}
                    {me.role === 'Driver' && o.status === 'AwaitingPickup' && (
                      <button className="btn" onClick={() => api.pickupOrder(o.id).then(() => { notify('Picked up'); loadOrders(); })}>
                        Confirm Pickup
                      </button>
                    )}
                    {me.role === 'Driver' && o.status === 'InTransit' && (
                      <button className="btn" onClick={() => api.deliverOrder(o.id).then(() => { notify('Delivered'); loadOrders(); })}>
                        Mark Delivered
                      </button>
                    )}
                    {me.role === 'Buyer' && o.status === 'Delivered' && (
                      <button className="btn" onClick={() => api.confirmOrder(o.id).then(() => { notify('Escrow released to farmer!'); loadOrders(); })}>
                        Confirm Delivery & Release Escrow
                      </button>
                    )}
                    {me.role === 'Buyer' && (o.status === 'Placed' || o.status === 'Accepted') && (
                      <button className="btn danger" onClick={() => api.cancelOrder(o.id).then(() => { notify('Cancelled'); loadOrders(); })}>
                        Cancel
                      </button>
                    )}
                  </div>
                </div>
              ))
            )}
          </div>
        )}

        {tab === 'harvests' && (
          !me || me.role !== 'Farmer' ? (
            <div className="card">
              <h3>Farmer Harvest Portal</h3>
              <p className="muted">Sign in as a Farmer (e.g. Demo Farmer +233200000301) to post produce.</p>
              <button className="btn" onClick={() => demoLogin('+233200000301', 'farmer')}>
                Quick Sign In as Demo Farmer
              </button>
            </div>
          ) : (
            <div className="grid">
              <form className="card" onSubmit={createListing}>
                <h3>Publish New Harvest</h3>
                <label className="label">Crop</label>
                <select value={newCropId} onChange={(e) => setNewCropId(e.target.value)}>
                  {crops.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
                <label className="label">Region</label>
                <select value={newRegionId} onChange={(e) => setNewRegionId(e.target.value)}>
                  {regions.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
                </select>
                <label className="label">Quantity</label>
                <input className="input" value={newQty} onChange={(e) => setNewQty(e.target.value)} type="number" />
                <label className="label">Price per unit (GHS)</label>
                <input className="input" value={newPriceGhs} onChange={(e) => setNewPriceGhs(e.target.value)} type="number" step="0.01" />
                <label className="label">Notes</label>
                <input className="input" value={newDesc} onChange={(e) => setNewDesc(e.target.value)} placeholder="Fresh morning harvest" />
                <button className="btn" style={{ marginTop: 12 }} type="submit">Publish Listing</button>
              </form>
              {myListings.map((l) => (
                <div className="card" key={l.id}>
                  <div className="row-between">
                    <h3>{l.crop}</h3>
                    <span className="price">{l.price} / {l.unit}</span>
                  </div>
                  <div className="muted">{l.quantityAvailable} {l.unit}(s) • {l.region} • {l.status}</div>
                  <button
                    className="btn"
                    onClick={() =>
                      api.restockListing(l.id, 20).then(() => {
                        notify(`Restocked +20 ${l.unit}(s) of ${l.crop}`);
                        loadFarmerListings();
                        loadMarket();
                      })
                    }
                  >
                    + Restock (+20)
                  </button>
                </div>
              ))}
            </div>
          )
        )}

        {tab === 'admin' && (
          !me || me.role !== 'Admin' ? (
            <div className="card">
              <h3>Admin Console</h3>
              <p className="muted">Sign in as Dwaba Admin (+233200000000) to review verifications, orders, and GMV metrics.</p>
              <button className="btn" onClick={() => demoLogin('+233200000000', 'admin')}>
                Quick Sign In as Dwaba Admin
              </button>
            </div>
          ) : (
            <div>
              {metrics && (
                <div className="stats-grid">
                  <div className="card"><div className="muted">Active Listings</div><div className="stat-val">{metrics.activeListings}</div></div>
                  <div className="card"><div className="muted">Orders (30d)</div><div className="stat-val">{metrics.orders}</div></div>
                  <div className="card"><div className="muted">Completed</div><div className="stat-val">{metrics.completedOrders}</div></div>
                  <div className="card"><div className="muted">GMV (GHS)</div><div className="stat-val">{(metrics.gmvMinor / 100).toFixed(2)}</div></div>
                  <div className="card"><div className="muted">Pending Verifications</div><div className="stat-val">{metrics.pendingVerifications}</div></div>
                </div>
              )}

              <div className="grid">
                <div className="card">
                  <h3>Pending Verifications ({verifications.length})</h3>
                  {verifications.length === 0 ? <p className="muted">No pending requests.</p> : verifications.map((v) => (
                    <div key={v.userId} className="row-between">
                      <div>
                        <strong>{v.fullName || v.phone}</strong>
                        <div className="muted">{v.role} • {v.region || 'Ashanti'}</div>
                      </div>
                      <button className="btn" onClick={() => api.adminApproveUser(v.userId).then(() => { notify('Approved'); loadAdmin(); })}>
                        Approve
                      </button>
                    </div>
                  ))}
                </div>

                <div className="card">
                  <h3>Recent Users ({adminUsers.length})</h3>
                  {adminUsers.slice(0, 8).map((u) => (
                    <div key={u.id} className="row-between">
                      <span className="muted">{u.fullName || u.phone} ({u.role})</span>
                      <span className="badge">{u.verificationStatus}</span>
                    </div>
                  ))}
                </div>

                <div className="card">
                  <h3>Recent Orders ({adminOrders.length})</h3>
                  {adminOrders.slice(0, 8).map((o) => (
                    <div key={o.id} className="row-between">
                      <span className="muted">{o.quantity}x {o.crop} ({o.buyerName})</span>
                      <span className="badge warn">{o.status} / {o.paymentStatus}</span>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          )
        )}

        {tab === 'account' && (
          <div className="grid">
            {import.meta.env.DEV && <div className="card">
              <h3>Backend API URL</h3>
              <input className="input" value={apiUrl} onChange={(e) => setApiUrl(e.target.value)} />
              <button className="btn secondary" onClick={() => { setApiBaseUrl(apiUrl); notify(`API URL set to ${getApiBaseUrl()}`); }}>
                Save API URL
              </button>
            </div>}

            {me ? (
              <div className="card">
                <h3>Signed In: {me.fullName || me.phone}</h3>
                <p className="muted">Role: {me.role} • Verification: {me.verificationStatus}</p>
                <p className="muted">User ID: {me.userId}</p>
                <button className="btn danger" onClick={() => { setAuthToken(null); setMe(null); notify('Signed out'); }}>
                  Sign Out
                </button>
              </div>
            ) : (
              <>
                <div className="card">
                  <h3>Phone OTP Sign-In</h3>
                  <label className="label">Role</label>
                  <select value={role} onChange={(e) => setRole(e.target.value)}>
                    <option value="buyer">Buyer</option>
                    <option value="farmer">Farmer</option>
                    <option value="driver">Driver</option>
                  </select>
                  <label className="label">Phone Number</label>
                  <input className="input" value={phone} onChange={(e) => setPhone(e.target.value)} />
                  {!otpSent ? (
                    <button
                      className="btn"
                      onClick={async () => {
                        const r = await api.requestOtp(phone, role);
                        setOtpSent(true);
                        if (r.devCode) setOtpCode(r.devCode);
                      }}
                    >
                      Request OTP
                    </button>
                  ) : (
                    <>
                      <label className="label">OTP Code</label>
                      <input className="input" value={otpCode} onChange={(e) => setOtpCode(e.target.value)} />
                      <button
                        className="btn"
                        onClick={async () => {
                          const a = await api.verifyOtp(phone, otpCode);
                          setAuthToken(a.token);
                          setMe(await api.getMe());
                          setOtpSent(false);
                          notify('Signed in!');
                        }}
                      >
                        Verify & Sign In
                      </button>
                    </>
                  )}
                </div>

                <div className="card">
                  <h3>Quick Demo Sign-In</h3>
                  <div className="demo-row">
                    {DEMO_ACCOUNTS.map((d) => (
                      <button key={d.phone} className="btn accent" onClick={() => demoLogin(d.phone, d.role)}>
                        {d.label}
                      </button>
                    ))}
                  </div>
                </div>
              </>
            )}
          </div>
        )}
      </main>

      <footer className="site-footer"><img src="/black-ninja.svg" alt="" width={37} height={40} />&copy; 2026 Masked Group. All rights reserved.</footer>

      {detail && (
        <div className="modal-backdrop" onClick={() => setDetail(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <div className="row-between">
              <h2>{detail.crop}</h2>
              <button className="btn secondary" onClick={() => setDetail(null)}>Close</button>
            </div>
            <p className="price" style={{ marginTop: 6 }}>{detail.price} / {detail.unit} ({detail.quantityAvailable} available)</p>
            <p className="muted">{detail.farmerName} • {detail.region}</p>
            {detail.description && <p style={{ marginTop: 8, fontSize: 13 }}>{detail.description}</p>}
            <label className="label">Quantity</label>
            <input className="input" type="number" value={orderQty} onChange={(e) => setOrderQty(e.target.value)} />
            <label className="label">Drop-off Address</label>
            <input className="input" value={dropoffAddress} onChange={(e) => setDropoffAddress(e.target.value)} />
            <label className="label">Note (optional)</label>
            <input className="input" value={buyerNote} onChange={(e) => setBuyerNote(e.target.value)} />
            <button className="btn" style={{ width: '100%', marginTop: 14 }} onClick={placeOrder}>
              Place Escrow Order (GHS {(((parseInt(orderQty, 10) || 0) * detail.pricePerUnitMinor) / 100).toFixed(2)})
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
