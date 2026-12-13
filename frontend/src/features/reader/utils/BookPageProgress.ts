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
  bookPageCount?: number,
): PageProgress => {
  const starts: number[] = [];
  let total = 0;
  const sectionPages = lengths.map((length, index) => {
    starts.push(total);
    const pages = measured[index] ?? Math.max(1, Math.round(length / unitsPerPage));
    total += pages;
    return pages;
  });

  const absoluteTotalPages =
    bookPageCount !== undefined && Number.isInteger(bookPageCount) && bookPageCount > 0
      ? bookPageCount
      : total;
  const getLayoutPage = (section: number, page: number): number =>
    starts[section] + Math.max(0, Math.min(page, sectionPages[section] - 1));

  // Map both scales from their first page to their last page.
  const getAbsolutePage = (section: number, page: number): number =>
    1 + Math.round(
      (getLayoutPage(section, page) * (absoluteTotalPages - 1)) /
        Math.max(1, total - 1),
    );

  const getLocation = (absolutePage: number): PageDestination => {
    const index = Math.max(
      0,
      Math.min(Math.round(absolutePage) - 1, absoluteTotalPages - 1),
    );
    const page = Math.round(
      (index * (total - 1)) / Math.max(1, absoluteTotalPages - 1),
    );
    let section = starts.length - 1;
    while (starts[section] > page) { section--; }
    return { section, page: page - starts[section], pages: sectionPages[section] };
  };

  const absoluteCurrentPage = getAbsolutePage(section, page);
  return {
    absoluteCurrentPage,
    absoluteTotalPages,
    progressPercent: Math.round(100 * (getLayoutPage(section, page) + 1) / total),
    getAbsolutePage,
    getLocation,
  };
};
