/**
 * Pour les tests seulement : jsdom ne sait pas ouvrir une boîte de dialogue modale, on imite le navigateur.
 * À appeler dans un beforeAll.
 */
export function imiterLesDialogues(): void {
  HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
    this.setAttribute('open', '');
  };
  HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
    this.removeAttribute('open');
    this.dispatchEvent(new Event('close'));
  };
}
