export interface PageDestination {
  section: number;
  page: number;
  pages: number;
}

export interface PageProgress {
  absoluteCurrentPage: number;
  absoluteTotalPages: number;
  progressPercent: number;
  getAbsolutePage(section: number, page: number): number;
  getLocation(absolutePage: number): PageDestination;
}

export const bookPageProgress = (
  lengths: number[],
  measured: Record<number, number>,
  unitsPerPage: number,
  section: number,
  page: number,
): PageProgress => {
  const starts: number[] = [];
  let total = 0;
  const sectionPages = lengths.map((length, index) => {
    starts.push(total);
    const pages = measured[index] ?? Math.max(1, Math.round(length / unitsPerPage));
    total += pages;
    return pages;
  });

  const getAbsolutePage = (section: number, page: number): number =>
    starts[section] + Math.max(0, Math.min(page, sectionPages[section] - 1)) + 1;

  const getLocation = (absolutePage: number): PageDestination => {
    const page = Math.max(0, Math.min(Math.round(absolutePage) - 1, total - 1));
    let section = starts.length - 1;
    while (starts[section] > page) { section--; }
    return { section, page: page - starts[section], pages: sectionPages[section] };
  };

  const absoluteCurrentPage = getAbsolutePage(section, page);
  return {
    absoluteCurrentPage,
    absoluteTotalPages: total,
    progressPercent: Math.round(100 * absoluteCurrentPage / total),
    getAbsolutePage,
    getLocation,
  };
};
