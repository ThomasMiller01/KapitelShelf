import AddIcon from "@mui/icons-material/Add";
import ChevronLeftIcon from "@mui/icons-material/ChevronLeft";
import ChevronRightIcon from "@mui/icons-material/ChevronRight";
import CloseIcon from "@mui/icons-material/Close";
import SaveIcon from "@mui/icons-material/Save";
import {
  Button,
  Chip,
  IconButton,
  InputAdornment,
  Stack,
  TextField,
} from "@mui/material";
import { useEffect, useState } from "react";
import { AutoComplete } from "./AutoComplete";
import { IconButtonWithTooltip } from "./IconButtonWithTooltip";

type ChipVariant = React.ComponentProps<typeof Chip>["variant"];

// match the look of the delete icon of the chip
const MoveButtonSX = {
  p: 0,
  fontSize: 18,
  color: "primary.main",
  bgcolor: "primary.contrastText",
  opacity: 0.7,
  "&:hover": { opacity: 1, bgcolor: "primary.contrastText" },
};

interface ItemListProps {
  itemName: string;
  items?: string[];
  onChange: (items: string[]) => void;
  width?: string;
  variant?: ChipVariant;
  square?: boolean;
  reorderable?: boolean;
  useAutocomplete?: boolean;
  autocompleteFetchSuggestions?: (value: string) => Promise<string[]>;
}

const ItemList: React.FC<ItemListProps> = ({
  itemName,
  items: initial = [],
  onChange,
  width = "25ch",
  variant = "filled",
  square = false,
  reorderable = false,
  useAutocomplete = false,
  autocompleteFetchSuggestions = undefined,
}) => {
  const [items, setItems] = useState<string[]>(initial);
  useEffect(() => {
    onChange(items);
  }, [items, onChange]);

  // keep items in sync with initial
  useEffect(() => {
    if (JSON.stringify(items) !== JSON.stringify(initial)) {
      setItems(initial);
    }
  }, [initial]);

  const [showAddTextfield, setShowAddTextfield] = useState(false);
  const [addTextfield, setAddTextfield] = useState("");
  const onSave = (value?: string): void => {
    const next: string = value ?? addTextfield;
    if (next !== "") {
      // dont allow duplicates
      setItems((items) =>
        reorderable && items.includes(next)
          ? items // keep the order set by the user
          : [...items.filter((x) => x !== next), next],
      );
    }

    onClose();
  };
  const onMove = (index: number, offset: number): void =>
    setItems((items) => {
      const next = [...items];
      const [moved] = next.splice(index, 1);
      next.splice(index + offset, 0, moved);
      return next;
    });
  const onKeyDown = (key: string): void => {
    if (key === "Enter") {
      onSave();
    }
  };
  const onClose = (): void => {
    setAddTextfield("");
    setShowAddTextfield(false);
  };

  return (
    <Stack
      direction="row"
      spacing={1}
      mb={1.5}
      flexWrap="wrap"
      alignItems="center"
    >
      {items.map((item, index) => (
        <Chip
          key={item}
          label={
            reorderable && items.length > 1 ? (
              <Stack direction="row" alignItems="center">
                {/* Move to the left */}
                {index !== 0 && (
                  <IconButtonWithTooltip
                    tooltip={`Move before ${items[index - 1]}`}
                    disableRipple
                    onClick={() => onMove(index, -1)}
                    sx={{ ...MoveButtonSX, ml: "-5px", mr: "7px" }}
                  >
                    <ChevronLeftIcon fontSize="inherit" />
                  </IconButtonWithTooltip>
                )}

                {/* Item */}
                {item}

                {/* Move to the right */}
                {index !== items.length - 1 && (
                  <IconButtonWithTooltip
                    tooltip={`Move after ${items[index + 1]}`}
                    disableRipple
                    onClick={() => onMove(index, 1)}
                    sx={{ ...MoveButtonSX, ml: "7px", mr: "-4px" }}
                  >
                    <ChevronRightIcon fontSize="inherit" />
                  </IconButtonWithTooltip>
                )}
              </Stack>
            ) : (
              item
            )
          }
          onDelete={() => setItems((items) => items.filter((x) => x !== item))}
          color="primary"
          variant={variant}
          sx={{ mb: "8px !important", borderRadius: square ? "8px" : "30px" }}
        />
      ))}
      {!showAddTextfield && (
        <Button
          variant="outlined"
          startIcon={<AddIcon />}
          size="small"
          sx={{ mb: "8px !important" }}
          onClick={() => setShowAddTextfield(true)}
        >
          Add {itemName}
        </Button>
      )}
      {showAddTextfield && (
        <Stack direction="row" spacing={1} alignItems="center">
          {useAutocomplete && autocompleteFetchSuggestions ? (
            <ItemListAutoComplete
              label={itemName}
              value={addTextfield}
              onChange={setAddTextfield}
              onKeyDown={onKeyDown}
              onSave={onSave}
              width={width}
              fetchSuggestions={autocompleteFetchSuggestions}
            />
          ) : (
            <ItemListTextField
              label={itemName}
              value={addTextfield}
              onChange={setAddTextfield}
              onKeyDown={onKeyDown}
              onSave={onSave}
              width={width}
            />
          )}
          <IconButton onClick={onClose}>
            <CloseIcon />
          </IconButton>
        </Stack>
      )}
    </Stack>
  );
};

interface ItemListTextFieldProps {
  label: string;
  value: string;
  onChange: (value: React.SetStateAction<string>) => void;
  onKeyDown: (key: string) => void;
  width: string;
  onSave: () => void;
}

const ItemListTextField: React.FC<ItemListTextFieldProps> = ({
  label,
  value,
  onChange,
  onKeyDown,
  width,
  onSave,
}) => {
  return (
    <TextField
      label={label}
      size="small"
      variant="outlined"
      value={value}
      autoFocus
      onChange={(event) => onChange(event.target.value)}
      onKeyDown={(event) => onKeyDown(event.key)}
      sx={{ width }}
      slotProps={{
        input: {
          endAdornment: (
            <InputAdornment position="end">
              <IconButton onClick={onSave} edge="end">
                <SaveIcon />
              </IconButton>
            </InputAdornment>
          ),
        },
      }}
    />
  );
};

interface ItemListAutoCompleteProps extends ItemListTextFieldProps {
  fetchSuggestions: (value: string) => Promise<string[]>;
}

const ItemListAutoComplete: React.FC<ItemListAutoCompleteProps> = ({
  label,
  value,
  onKeyDown,
  width,
  onSave,
  fetchSuggestions,
}) => {
  return (
    <AutoComplete
      label={label}
      size="small"
      variant="outlined"
      value={value}
      autoFocus
      onChange={onSave}
      onKeyDown={(event) => onKeyDown(event.key)}
      sx={{ width }}
      fetchSuggestions={fetchSuggestions}
    />
  );
};

export default ItemList;
