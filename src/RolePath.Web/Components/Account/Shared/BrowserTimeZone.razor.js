customElements.define('browser-time-zone', class extends HTMLElement {
  connectedCallback() {
    const form = this.closest('form');
    const input = form?.elements.namedItem(this.getAttribute('input-name'));
    
    if(!input || input.Value)
      return;
    
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    if (zone)
      input.value = zone;
  }
});