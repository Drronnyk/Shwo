import { PhotoFond } from './ui/carrousel-fond';

/**
 * Les photos des scènes de connexion et d'accueil, rangées dans public/images/fond/.
 * Source et licence de chacune : docs/photos.md. Liste vide : la scène garde sa nuit violette (et l'accueil son emblème).
 */
export const PHOTOS_CONNEXION: PhotoFond[] = [
  {
    src: '/images/fond/groupe-lagos.webp',
    auteur: 'Ninthgrid',
    lien: 'https://unsplash.com/photos/a-group-of-people-sitting-around-a-white-table-AekHsx1SxXQ',
  },
  {
    src: '/images/fond/participation-lagos.webp',
    auteur: 'Ninthgrid',
    lien: 'https://unsplash.com/photos/a-group-of-people-sitting-around-a-table--f8T1PHM0L4',
    cadrage: 'center 40%',
  },
];

export const PHOTOS_ACCUEIL: PhotoFond[] = [
  {
    src: '/images/fond/formation-abuja.webp',
    auteur: 'Code Ninja',
    lien: 'https://unsplash.com/photos/two-men-using-laptop-computes-DThlV4dYlnE',
    cadrage: '40% center',
  },
  {
    src: '/images/fond/tutorat-lagos.webp',
    auteur: 'Francis Odeyemi',
    lien: 'https://unsplash.com/photos/a-couple-of-people-sitting-at-a-table-with-a-laptop-T4QfHGrqT5k',
  },
  {
    src: '/images/fond/amphitheatre.webp',
    auteur: 'Vitaly Gariev',
    lien: 'https://unsplash.com/photos/students-talking-in-a-lecture-hall-during-class-9faEJgSvmjc',
    cadrage: '60% center',
  },
];
